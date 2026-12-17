using UnityEngine;
    
namespace HarryTools.ServiceLocator.Example {
    public class ExampleEntity : MonoBehaviour {
        // ==================== VARIABLES ===================
        #region Private Variables
        // Services
        [Service] private IExampleService exampleService;
        #endregion
        
        // ==================== START ====================
        private void Awake() {
            // Services
            ServiceProvider.Instance.GetServices(this);
        }

        private void Start() {
            // Dependiendo del Scope escogido, saldrá un mensaje u otro
            exampleService.ExampleMethod();
        }
    }
}