using UnityEngine;

namespace ThePoniesBehaviour {

public static class BehaviourManager {
    private static bool registered;

    // Register from this assembly so the player never needs a DLL path or reflection.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void LoadBehaviour() {
        // With domain reload disabled, the static provider lists survive play sessions.
        if (registered) return;
        PonyActions.RegisterActionProviders();
        Model.Behaviours.BehaviourManager.AddObjectBehaviourProvider(new ObjectBehaviours());
        registered = true;
    }
}

}