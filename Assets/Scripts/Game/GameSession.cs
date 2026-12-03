using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Game
{
    /// Starts a play session: shows the wallet on the HUD and sends the welcome messages
    /// (Khalti asking if you've eaten, the uncle lending his taxi).
    public sealed class GameSession : MonoBehaviour
    {
        public bool welcomeMessages = true;

        void Start()
        {
            EventBus.Publish(new WalletChanged { Millimes = GameState.Wallet.millimes });
            Achievements.PublishUnlocked();
            if (!welcomeMessages || SaveSystem.Loaded) return;   // a returning player has had them
            EventBus.Publish(new PhoneMessage { FromKey = "msg.uncle.name", TextKey = "msg.uncle.taxi" });
            EventBus.Publish(new PhoneMessage { FromKey = "msg.khalti.name", TextKey = "msg.khalti.welcome" });
        }
    }
}
