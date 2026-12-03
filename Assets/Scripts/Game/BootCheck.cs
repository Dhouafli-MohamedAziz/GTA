using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Game
{
    public struct BootPing : IGameEvent { public string Source; }

    public class BootCheck : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        void OnEnable() { EventBus.Subscribe<BootPing>(OnPing); }
        void OnDisable() { EventBus.Unsubscribe<BootPing>(OnPing); }

        void Start()
        {
            if (config == null)
            {
                Debug.LogError("BootCheck: GameConfig is not assigned.");
                return;
            }

            Debug.Log($"Boot OK. Origin {config.originLat}, {config.originLon}");
            EventBus.Publish(new BootPing { Source = "BootCheck" });
        }

        void OnPing(BootPing p) { Debug.Log($"Ping received from {p.Source}"); }
    }
}
