using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.TextEffects;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.ResourceManagement.AsyncOperations;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.Dialogue {
    /// <summary> One dialogue in progress, created by <see cref="Dialogue.Start"/> </summary>
    public sealed class DialogueRun {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Nodes a run may cross in one tick without waiting before it is treated as an endless loop
        private const int MaxStepsPerTick = 1000;

        private enum Phase {
            Enter,
            DelayBefore,
            BeforeActions,
            Showing,
            EndActions,
            DelayAfter,
            WaitActions,
            Choice
        }

        private readonly struct CallFrame {
            public readonly DialogueAsset Asset;
            public readonly JumpNode Jump;

            public CallFrame(DialogueAsset _asset, JumpNode _jump) {
                Asset = _asset;
                Jump = _jump;
            }
        }

        private readonly Stack<CallFrame> calls = new Stack<CallFrame>();
        private Phase phase;
        private float clock;
        private float waitUntil;
        private ActionHandle awaited;
        private ILineHandle lineHandle;
        private LinePresentation presentation;
        // Self of the current line's actions
        private DialogueActor lineActor;
        private RunState stateBeforePause;
        // The run stays paused while either is set: a Pause call, or the ambient policy of the main run
        private bool pausedByCall;
        private bool heldByMain;
        // The start node's entry is announced on the first tick, once the caller has subscribed
        private bool startEntryPending;

        // Requests made while the run is ticking are applied once the current step is done
        private bool ticking;
        private bool stopRequested;
        private bool advanceRequested;

        // Frame in which the player answered the last choice. The press that answers must not advance the line that follows
        private int answeredFrame = -1;
        private bool pauseRequested;
        private bool skipRequested;
        private ChoiceOption choiceRequested;

        // Runs, in order and one after the other, what a skip passes over and the text events of lines without view
        private TextEventQueue eventQueue;
        private ParsedText eventsParsed;
        #endregion

        #region Public Variables
        /// <summary> The dialogue that was started </summary>
        public DialogueAsset Asset { get; }

        /// <summary> The dialogue the current node belongs to. Differs from <see cref="Asset"/> after a jump </summary>
        public DialogueAsset CurrentAsset { get; private set; }

        public bool IsMain { get; }
        public RunState State { get; private set; } = RunState.Running;

        /// <summary> The node being run </summary>
        public DialogueNode Current { get; private set; }

        public DialogueTime Time { get; }

        /// <summary> The player may skip this dialogue </summary>
        public bool CanSkip => Asset.AllowSkip;

        /// <summary> True while the run moves through the graph without showing lines </summary>
        public bool IsSkipping { get; private set; }

        /// <summary> The choice waiting for an answer, or null </summary>
        public ChoicePrompt CurrentChoice { get; private set; }

        /// <summary> Raised each time the run enters a node, with <see cref="CurrentAsset"/> already set to the asset that holds it. The Start node is announced on the run's first update; a run that is paused then, including by the main run's ambient policy, announces it when it resumes </summary>
        public event Action<DialogueRun, DialogueNode> NodeEntered;
        public event Action<DialogueRun, LineNode> LineStarted;
        public event Action<DialogueRun, LineNode> LineEnded;
        public event Action<DialogueRun, ChoicePrompt> ChoicePresented;

        /// <summary> Raised when an option is chosen, by the player, the timer or an ambient dialogue. Not raised for the no answer output </summary>
        public event Action<DialogueRun, ChoiceOption> ChoiceMade;

        public event Action<DialogueRun, EndReason> Ended;
        #endregion

        #region Internal Variables
        internal DialogueStartOptions Options { get; }

        /// <summary> Seconds this run has ticked on its own clock. Frozen while paused </summary>
        internal float Clock => clock;
        #endregion

        #region Private Properties
        // Moving through the graph or waiting for a choice
        private bool IsActive => State == RunState.Running || State == RunState.WaitingChoice;
        #endregion

        // ==================== START ====================
        internal DialogueRun(DialogueAsset _asset, DialogueStartOptions _options) {
            Asset = _asset;
            CurrentAsset = _asset;
            Options = _options;
            IsMain = _options.IsMain;
            Time = _options.Time ?? (_asset.OverrideTime ? _asset.Time : DialogueSettings.Current.DefaultTime);
            Current = _asset.Start;
            phase = Phase.Enter;
            startEntryPending = true;
        }

        // ==================== CONTROL ====================
        #region Control
        /// <summary> Player input for the line on screen. Ignored in the frame a choice is answered, so one press does not do both </summary>
        public void Advance() {
            if (State != RunState.Running) return;
            if (Dialogue.IsCurrentFrame(answeredFrame)) return;
            if (ticking) {
                advanceRequested = true;
                return;
            }
            lineHandle?.Advance();
        }

        /// <summary> Freezes the run, its timers and its line. Actions already running are not paused </summary>
        public void Pause() {
            if (State == RunState.Ended) return;
            pausedByCall = true;
            UpdatePause();
        }

        /// <summary> Undoes <see cref="Pause"/>. A run held by the main run's ambient policy stays paused until the main run ends </summary>
        public void Resume() {
            if (State == RunState.Ended) return;
            pausedByCall = false;
            UpdatePause();
        }

        /// <summary> Moves on without showing lines, running what they would have run, up to the next choice or the end. Ignored when the dialogue cannot be skipped </summary>
        public void Skip() {
            if (!CanSkip || State != RunState.Running || IsSkipping) return;
            skipRequested = true;
            if (ticking) return;
            RunSteps();
        }

        /// <summary> Ends the run with <see cref="EndReason.Stopped"/> </summary>
        public void Stop() {
            if (State == RunState.Ended) return;
            if (ticking) {
                stopRequested = true;
                return;
            }
            Finish(EndReason.Stopped);
        }
        #endregion

        // ==================== TICK ====================
        #region Tick
        /// <summary> Moves through the graph until something has to wait </summary>
        internal void Tick(float _scaledDt, float _unscaledDt) {
            if (ticking || !IsActive) return;
            clock += Time == DialogueTime.Scaled ? _scaledDt : _unscaledDt;
            RunSteps();
        }

        /// <summary> Applies pending requests, then steps until the run has to wait </summary>
        private void RunSteps() {
            ticking = true;
            try {
                if (startEntryPending) {
                    startEntryPending = false;
                    RaiseNodeEntered(Current);
                }
                if (ApplyRequests()) return;
                for (int _steps = 0; ; _steps++) {
                    if (_steps >= MaxStepsPerTick) {
                        Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}' crossed {MaxStepsPerTick} nodes in one frame without waiting. Stopped to avoid an endless loop.");
                        Finish(EndReason.Stopped);
                        break;
                    }
                    bool _moved = Step();
                    if (ApplyRequests() || !IsActive) break;
                    // A skip requested during the step has moved the run on already
                    if (!_moved && !IsSkipping) break;
                }
            } finally {
                ticking = false;
            }
        }

        /// <summary> Applies what was asked during the last step </summary>
        /// <returns> True when the run must stop moving this tick </returns>
        private bool ApplyRequests() {
            if (State == RunState.Ended) return true;
            if (skipRequested) {
                skipRequested = false;
                if (State == RunState.Running && !IsSkipping) BeginSkip();
                if (State == RunState.Ended) return true;
            }
            if (stopRequested) {
                Finish(EndReason.Stopped);
                return true;
            }
            if (advanceRequested) {
                advanceRequested = false;
                lineHandle?.Advance();
            }
            if (pauseRequested) {
                pauseRequested = false;
                ApplyPause();
                return true;
            }
            return false;
        }

        /// <summary> Runs one step of the current node </summary>
        /// <returns> True when the run moved on, false when it has to wait </returns>
        private bool Step() {
            switch (phase) {
                case Phase.Enter:
                    if (IsSkipping) SkipThrough(Current);
                    else Enter(Current);
                    return true;

                case Phase.DelayBefore:
                    if (clock < waitUntil) return false;
                    awaited = RunActions(((LineNode)Current).Before.Actions, SelfOf(lineActor));
                    phase = Phase.BeforeActions;
                    return true;

                case Phase.BeforeActions:
                    if (IsAwaiting()) return false;
                    PresentLine();
                    return true;

                case Phase.Showing:
                    if (!lineHandle.IsFinished) return false;
                    EndLine();
                    return true;

                case Phase.EndActions:
                    if (IsAwaiting()) return false;
                    waitUntil = clock + ((LineNode)Current).DelayAfter;
                    phase = Phase.DelayAfter;
                    return true;

                case Phase.DelayAfter:
                    if (clock < waitUntil) return false;
                    GoTo(((LineNode)Current).Next);
                    return true;

                case Phase.WaitActions:
                    if (IsAwaiting()) return false;
                    GoTo(((ActionsNode)Current).Next);
                    return true;

                case Phase.Choice:
                    if (choiceRequested != null) {
                        ChoiceOption _option = choiceRequested;
                        choiceRequested = null;
                        TakeOption(_option);
                        return true;
                    }
                    if (!CurrentChoice.TimedOut) return false;
                    TimeOut();
                    return true;

                default:
                    return false;
            }
        }

        private bool IsAwaiting() {
            if (awaited != null && awaited.IsRunning) return true;
            awaited = null;
            return false;
        }
        #endregion

        // ==================== NODES ====================
        #region Nodes
        private void Enter(DialogueNode _node) {
            switch (_node) {
                case StartNode _start:
                    GoTo(_start.Next);
                    break;

                case LineNode _line:
                    lineActor = ResolveActor(_line);
                    waitUntil = clock + _line.DelayBefore;
                    phase = Phase.DelayBefore;
                    break;

                case ActionsNode _actions:
                    ActionHandle _handle = RunActions(_actions.Actions, null);
                    if (_handle != null && _actions.WaitForCompletion) {
                        awaited = _handle;
                        phase = Phase.WaitActions;
                    } else {
                        GoTo(_actions.Next);
                    }
                    break;

                case BranchNode _branch:
                    GoTo(PickCase(_branch));
                    break;

                case ChoiceNode _choice:
                    Offer(_choice);
                    break;

                case JumpNode _jump:
                    Jump(_jump);
                    break;

                case EndNode _:
                    EndOrReturn();
                    break;

                default:
                    Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}': {_node.GetType().Name} is not supported here. The dialogue ends.");
                    EndOrReturn();
                    break;
            }
        }

        private NodeOutput PickCase(BranchNode _branch) {
            LogicContext _context = Context(null);
            for (int _i = 0; _i < _branch.Cases.Count; _i++) {
                BranchCase _case = _branch.Cases[_i];
                if (_case == null) continue;
                if (_case.Conditions == null || _case.Conditions.Check(_context)) return _case.Next;
            }
            return _branch.Otherwise;
        }

        private void Jump(JumpNode _jump) {
            DialogueAsset _target = _jump.Target;
            if (_target == null || _target.Start == null) {
                Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}': jump node without a target dialogue or with a target without start node.");
                if (_jump.Mode == JumpMode.CallAndReturn) GoTo(_jump.Next);
                else EndOrReturn();
                return;
            }

            if (_jump.Mode == JumpMode.CallAndReturn) calls.Push(new CallFrame(CurrentAsset, _jump));
            CurrentAsset = _target;
            MoveTo(_target.Start);
        }
        #endregion

        // ==================== LINES ====================
        #region Lines
        private void PresentLine() {
            LineNode _line = (LineNode)Current;
            DialogueSettings _settings = DialogueSettings.Current;
            LineLifetime _lifetime = _line.OverrideLifetime ? _line.Lifetime : _settings.DefaultLifetime;
            AdvanceMode _advance = _line.OverrideAdvance ? _line.Advance : _settings.DefaultAdvance;

            presentation = new LinePresentation(this, _line, lineActor, _lifetime, _advance, Time);
            ILineChannel _channel = Dialogue.ResolveChannel(presentation);
            lineHandle = _channel.Present(presentation) ?? HeadlessLineChannel.Instance.Present(presentation);
            phase = Phase.Showing;

            LineStarted?.Invoke(this, _line);
            Dialogue.RaiseLineStarted(this, _line);
            DialogueHistory.RecordLine(this, _line);
            RunActions(_line.OnStart.Actions, SelfOf(lineActor));
        }

        private void EndLine() {
            LineNode _line = (LineNode)Current;
            // No view fired these text events: they run from the line's text, in order
            int _unfired = UnfiredEventsFrom(lineHandle);
            if (_unfired >= 0) EnqueueTextEvents(_line, false, _unfired);
            ReleaseLine();
            awaited = RunActions(_line.OnEnd.Actions, SelfOf(lineActor));
            phase = Phase.EndActions;
        }

        /// <summary> Lets go of the line on screen, if any, and raises LineEnded </summary>
        private void ReleaseLine() {
            if (lineHandle == null) return;
            ILineHandle _handle = lineHandle;
            LineNode _line = presentation.Line;
            lineHandle = null;
            presentation = null;

            _handle.Release();
            LineEnded?.Invoke(this, _line);
            Dialogue.RaiseLineEnded(this, _line);
        }
        #endregion

        // ==================== CHOICES ====================
        #region Choices
        /// <summary> Shows the choice in a main run. An ambient run answers at once </summary>
        private void Offer(ChoiceNode _node) {
            ChoicePrompt _prompt = new ChoicePrompt(this, _node, Context(null));

            if (!IsMain) {
                if (Dialogue.WarnedAmbientChoice.Add(CurrentAsset)) {
                    Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}': an ambient dialogue reached a choice. It is answered with the default option.");
                }
                ChoiceOption _option = _prompt.Fallback();
                if (_option != null) TakeOption(_option);
                else TakeNoOption(_node);
                return;
            }

            if (!_prompt.HasAvailable) {
                TakeNoOption(_node);
                return;
            }

            CurrentChoice = _prompt;
            State = RunState.WaitingChoice;
            phase = Phase.Choice;
            ChoicePresented?.Invoke(this, _prompt);
            Dialogue.RaiseChoicePresented(this, _prompt);
            Dialogue.ChoiceShown?.Invoke(_prompt);
        }

        /// <summary> Called by the open prompt. Applied at once, or after the current step when the run is ticking </summary>
        internal void RequestChoice(ChoicePrompt _prompt, ChoiceOption _option) {
            if (State != RunState.WaitingChoice || _prompt != CurrentChoice || choiceRequested != null) return;
            if (ticking) {
                choiceRequested = _option;
                return;
            }

            ticking = true;
            try {
                TakeOption(_option);
            } finally {
                ticking = false;
            }
            if (skipRequested) RunSteps();
            else ApplyRequests();
        }

        private void TimeOut() {
            ChoicePrompt _prompt = CurrentChoice;
            ChoiceOption _option = _prompt.Node.TimeoutRule == TimeoutRule.ChooseSelected ? _prompt.Fallback() : null;
            if (_option != null) {
                TakeOption(_option);
                return;
            }
            CloseChoice();
            GoTo(_prompt.Node.NoAnswer);
        }

        /// <summary> Remembers the option, runs its actions without waiting and follows it </summary>
        private void TakeOption(ChoiceOption _option) {
            CloseChoice();
            answeredFrame = UnityEngine.Time.frameCount;
            DialogueMemory.MarkChosen(CurrentAsset, _option.Id);
            DialogueHistory.RecordChoice(this, _option);
            ChoiceMade?.Invoke(this, _option);
            Dialogue.RaiseChoiceMade(this, _option);
            // While skipping, an option answered on its own keeps its place among the queued actions
            if (IsSkipping) Enqueue(_option.OnChosen, null);
            else RunActions(_option.OnChosen, null);
            GoTo(_option.Next);
        }

        /// <summary> No option can be chosen: the no answer output, or the end with a warning when it is not connected </summary>
        private void TakeNoOption(ChoiceNode _node) {
            if (!_node.NoAnswer.IsConnected) {
                Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}': a choice has no option to offer and its no answer output is not connected. The dialogue ends there.");
            }
            GoTo(_node.NoAnswer);
        }

        /// <summary> Closes the open choice, if any, and lets the run move again </summary>
        private void CloseChoice() {
            choiceRequested = null;
            if (CurrentChoice == null) return;
            ChoicePrompt _prompt = CurrentChoice;
            CurrentChoice = null;
            _prompt.IsOpen = false;
            if (State == RunState.WaitingChoice) State = RunState.Running;
            Dialogue.ChoiceHidden?.Invoke(_prompt);
        }
        #endregion

        // ==================== SKIP ====================
        #region Skip
        /// <summary> Leaves the current node the way a skip does and clears this run's lines from the screen. The visible line is skipped and released; actions being awaited keep running unawaited </summary>
        private void BeginSkip() {
            IsSkipping = true;
            LeaveNodeSkipping();
            // The lines of this run still on screen leave, whatever the node the skip started in
            Dialogue.RunSkipped?.Invoke(this);
        }

        private void LeaveNodeSkipping() {
            switch (phase) {
                case Phase.DelayBefore:
                    // The line has not started yet: it is skipped whole
                    phase = Phase.Enter;
                    break;

                case Phase.BeforeActions: {
                    LineNode _line = (LineNode)Current;
                    // The rest of the line waits in the queue for the before actions already running
                    if (awaited != null && awaited.IsRunning) Enqueue(new ActionList(new WaitForHandle(awaited)), null);
                    awaited = null;
                    EnqueueSkipped(_line.OnStart);
                    EnqueueTextEvents(_line, true);
                    EnqueueSkipped(_line.OnEnd);
                    GoTo(_line.Next);
                    break;
                }

                case Phase.Showing: {
                    // A line with view fires its own skipped text events as it is skipped; for one without view the run queues them
                    LineNode _line = (LineNode)Current;
                    int _unfired = UnfiredEventsFrom(lineHandle);
                    lineHandle.Skip();
                    if (_unfired >= 0) EnqueueTextEvents(_line, true, _unfired);
                    ReleaseLine();
                    EnqueueSkipped(_line.OnEnd);
                    GoTo(_line.Next);
                    break;
                }

                case Phase.EndActions:
                    awaited = null;
                    GoTo(((LineNode)Current).Next);
                    break;

                case Phase.DelayAfter:
                    GoTo(((LineNode)Current).Next);
                    break;

                case Phase.WaitActions:
                    awaited = null;
                    GoTo(((ActionsNode)Current).Next);
                    break;
            }
        }

        /// <summary> Crosses the node without showing or waiting. Lines and actions nodes queue their actions; a choice offered to the player ends the skip </summary>
        private void SkipThrough(DialogueNode _node) {
            switch (_node) {
                case LineNode _line:
                    lineActor = ResolveActor(_line);
                    EnqueueSkipped(_line.Before);
                    EnqueueSkipped(_line.OnStart);
                    EnqueueTextEvents(_line, true);
                    EnqueueSkipped(_line.OnEnd);
                    GoTo(_line.Next);
                    break;

                case ActionsNode _actions:
                    if (_actions.RunWhenSkipped) Enqueue(_actions.Actions, null);
                    GoTo(_actions.Next);
                    break;

                case ChoiceNode _choice:
                    Offer(_choice);
                    if (State == RunState.WaitingChoice) IsSkipping = false;
                    break;

                default:
                    Enter(_node);
                    break;
            }
        }

        private void EnqueueSkipped(SkippableActions _actions) {
            if (_actions != null && _actions.RunWhenSkipped) Enqueue(_actions.Actions, SelfOf(lineActor));
        }

        /// <summary> Queues the events of the line's markup, in text order, from its current text. A skipped line only queues the events that run when skipped. When the localized text is not available at once, a placeholder keeps their place in the queue and runs them once it arrives </summary>
        /// <param name="_from"> Index, among the event tags of the text, of the first one to queue </param>
        private void EnqueueTextEvents(LineNode _line, bool _skipped, int _from = 0) {
            TextEventTable _table = _line.Events;
            if (_table == null || _table.Entries.Count == 0) return;
            string _text = Dialogue.ResolveLineText(_line);
            if (_text == null && Dialogue.LineTextResolver == null && _line.Text != null && !_line.Text.IsEmpty) {
                Enqueue(new ActionList(new LocalizedTextEvents(_line.Text, _table, _skipped, _from)), SelfOf(lineActor));
                return;
            }
            if (string.IsNullOrEmpty(_text)) return;

            if (eventsParsed == null) eventsParsed = new ParsedText();
            TextParser.Parse(_text, TextEffectsSettings.Current, eventsParsed);
            List<TextCommand> _commands = eventsParsed.Commands;
            int _ordinal = 0;
            for (int _i = 0; _i < _commands.Count; _i++) {
                if (_commands[_i].Type != TextCommandType.Event) continue;
                if (_ordinal++ < _from) continue;
                if (!_table.TryGetEvent(_commands[_i].Name, out ActionList _actions, out bool _runWhenSkipped)) continue;
                if (!_skipped || _runWhenSkipped) Enqueue(_actions, SelfOf(lineActor));
            }
        }

        /// <summary> Called by a line channel skipping a line whose text it has not shown yet: its text events join the skip queue </summary>
        internal void EnqueueTextEventsForSkip(LineNode _line) {
            if (IsSkipping) EnqueueTextEvents(_line, true);
        }

        /// <summary> Index of the first text event that no view fired for the handle's line, or -1 when a view fires them </summary>
        private static int UnfiredEventsFrom(ILineHandle _handle) {
            return _handle is IViewlessLineHandle _viewless ? _viewless.UnfiredEventsFrom : -1;
        }

        /// <summary> Called by a line channel for a skipped event of the line it is revealing: it joins the skip queue, in order with the rest of the skip </summary>
        internal void EnqueueForSkip(ActionList _actions, GameObject _self) {
            Enqueue(_actions, _self);
        }

        /// <summary> Waits for the localized text, then runs the events of its markup one after the other. A skipped line only runs the events that run when skipped </summary>
        private sealed class LocalizedTextEvents : IAction {
            private readonly LocalizedString text;
            private readonly TextEventTable table;
            private readonly bool skipped;
            private readonly int from;

            public LocalizedTextEvents(LocalizedString _text, TextEventTable _table, bool _skipped, int _from) {
                text = _text;
                table = _table;
                skipped = _skipped;
                from = _from;
            }

            public async UniTask Run(LogicContext _context, CancellationToken _token) {
                AsyncOperationHandle<string> _operation;
                try {
                    _operation = text.GetLocalizedStringAsync();
                } catch (Exception) {
                    return;
                }
                while (!_operation.IsDone) await UniTask.Yield(PlayerLoopTiming.Update, _token);
                if (_operation.Status != AsyncOperationStatus.Succeeded || string.IsNullOrEmpty(_operation.Result)) return;

                ParsedText _parsed = new ParsedText();
                TextParser.Parse(_operation.Result, TextEffectsSettings.Current, _parsed);
                List<TextCommand> _commands = _parsed.Commands;
                int _ordinal = 0;
                for (int _i = 0; _i < _commands.Count; _i++) {
                    if (_commands[_i].Type != TextCommandType.Event) continue;
                    if (_ordinal++ < from) continue;
                    if (!table.TryGetEvent(_commands[_i].Name, out ActionList _actions, out bool _runWhenSkipped)) continue;
                    if ((!skipped || _runWhenSkipped) && _actions != null) await _actions.RunAsync(_context, _token);
                }
            }
        }

        /// <summary> Finishes when the handle is no longer running </summary>
        private sealed class WaitForHandle : IAction {
            private readonly ActionHandle handle;

            public WaitForHandle(ActionHandle _handle) {
                handle = _handle;
            }

            public async UniTask Run(LogicContext _context, CancellationToken _token) {
                while (handle.IsRunning) await UniTask.Yield(PlayerLoopTiming.Update, _token);
            }
        }

        /// <summary> Queued actions run one after the other without holding the run </summary>
        private void Enqueue(ActionList _actions, GameObject _self) {
            if (_actions == null || _actions.IsEmpty) return;
            if (eventQueue == null) eventQueue = new TextEventQueue();
            eventQueue.Enqueue(_actions, Context(_self));
        }
        #endregion

        // ==================== FLOW ====================
        #region Flow
        private void MoveTo(DialogueNode _node) {
            Current = _node;
            phase = Phase.Enter;
            RaiseNodeEntered(_node);
        }

        private void RaiseNodeEntered(DialogueNode _node) {
            NodeEntered?.Invoke(this, _node);
            Dialogue.RaiseNodeEntered(this, _node);
        }

        /// <summary> Follows the output, or ends when it is not connected </summary>
        private void GoTo(NodeOutput _output) {
            if (_output == null || !_output.IsConnected) {
                EndOrReturn();
                return;
            }

            DialogueNode _node = CurrentAsset.Find(_output.Target);
            if (_node == null) {
                Logger.LogWarning(Dialogue.LogCategory, $"Dialogue '{CurrentAsset.name}': an output points to a missing node. The dialogue ends there.");
                EndOrReturn();
                return;
            }
            MoveTo(_node);
        }

        /// <summary> Returns to the last called jump node, or completes the run </summary>
        private void EndOrReturn() {
            if (calls.Count == 0) {
                Finish(IsSkipping ? EndReason.Skipped : EndReason.Completed);
                return;
            }

            CallFrame _frame = calls.Pop();
            CurrentAsset = _frame.Asset;
            GoTo(_frame.Jump.Next);
        }

        /// <summary> Pauses an ambient run while the main run plays. Independent of <see cref="Pause"/> and <see cref="Resume"/> </summary>
        internal void HoldForMain() {
            if (State == RunState.Ended) return;
            heldByMain = true;
            UpdatePause();
        }

        /// <summary> Called as the main run ends </summary>
        internal void ReleaseHoldForMain() {
            if (State == RunState.Ended) return;
            heldByMain = false;
            UpdatePause();
        }

        /// <summary> Pauses or resumes the run as its two pause reasons ask, at once or after the current step when the run is ticking </summary>
        private void UpdatePause() {
            bool _paused = pausedByCall || heldByMain;
            if (ticking) {
                pauseRequested = _paused;
                return;
            }
            if (_paused) {
                ApplyPause();
            } else if (State == RunState.Paused) {
                State = stateBeforePause;
                lineHandle?.SetPaused(false);
            }
        }

        private void ApplyPause() {
            if (State == RunState.Paused || State == RunState.Ended) return;
            stateBeforePause = State;
            State = RunState.Paused;
            lineHandle?.SetPaused(true);
        }

        private void Finish(EndReason _reason) {
            if (State == RunState.Ended) return;
            State = RunState.Ended;
            IsSkipping = false;
            stopRequested = false;
            advanceRequested = false;
            pauseRequested = false;
            skipRequested = false;
            calls.Clear();

            // The event queue is left running: what it holds was already happening when the run ended

            if (awaited != null && awaited.IsRunning) awaited.Cancel();
            awaited = null;

            // Unregistered before any handler runs, so one that throws cannot keep the run, or the main slot, taken
            Dialogue.Unregister(this);
            DialogueHistory.OnRunEnded(this);
            try {
                ReleaseLine();
            } finally {
                try {
                    CloseChoice();
                } finally {
                    Ended?.Invoke(this, _reason);
                    Dialogue.RaiseEnded(this, _reason);
                }
            }
        }

        private ActionHandle RunActions(ActionList _actions, GameObject _self) {
            if (_actions == null || _actions.IsEmpty) return null;
            return _actions.Run(Context(_self));
        }

        private static GameObject SelfOf(DialogueActor _actor) {
            return _actor != null ? _actor.gameObject : null;
        }

        /// <summary> The actor of the line's character: explicit binding, then the registered actor nearest to the origin, then none </summary>
        private DialogueActor ResolveActor(LineNode _line) {
            DialogueCharacter _character = _line.Character;
            if (_character == null) return null;

            List<ActorBinding> _bindings = Options.Actors;
            if (_bindings != null) {
                for (int _i = 0; _i < _bindings.Count; _i++) {
                    ActorBinding _binding = _bindings[_i];
                    if (_binding != null && _binding.Character == _character && _binding.Actor != null) return _binding.Actor;
                }
            }

            Vector3? _near = Options.Origin != null ? Options.Origin.transform.position : (Vector3?)null;
            return DialogueActors.Find(_character, _near);
        }

        private LogicContext Context(GameObject _self) {
            return new LogicContext(_self, Options.Origin);
        }
        #endregion
    }
}
