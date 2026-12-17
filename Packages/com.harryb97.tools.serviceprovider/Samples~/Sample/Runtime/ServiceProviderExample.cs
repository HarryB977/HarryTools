using UnityEngine;
using HarryTools.ServiceLocator.Example.Dev;
using HarryTools.ServiceLocator.Example.Prod;

namespace HarryTools.ServiceLocator.Example {
    [DefaultExecutionOrder(-1)]
    public class ServiceProvider : ServiceProviderBase<ServiceProvider> {
        public enum Context { Development, Production }

        // ==================== VARIABLES ===================
        #region Properties
        protected override IServiceScope Scope => scope;
        #endregion

        #region Private Variables
        private IServiceScope scope;
        [SerializeField] private Context context;
        #endregion

        // ==================== START ====================
        private void Awake() {
            Initialize();
        }

        // ==================== METHODS ====================
        protected override void SetScope() {
            // The scope can be chosen in any way. Here, with an enum in the inspector
            scope = context == Context.Development ? new DevScopeExample() : new ProdScopeExample();
        }
    }
}
