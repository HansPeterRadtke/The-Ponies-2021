using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    // Enter the neighborhood directly, as in the original retail game.
    public sealed class CottageMenu : MonoBehaviour {
        internal static void Install(Button[] buttons) {
            Camera.main.gameObject.AddComponent<NeighborhoodView>().Install(buttons);
        }
    }
}
