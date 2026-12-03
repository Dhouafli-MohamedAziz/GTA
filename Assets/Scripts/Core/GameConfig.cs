using UnityEngine;

namespace Tunisia.Core
{
    [CreateAssetMenu(menuName = "Tunisia/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("World")]
        public double originLat = 36.7983;
        public double originLon = 10.1714;
        public float textureTileSize = 3.2f;

        [Header("Budgets")]
        public int maxPedestrians = 60;
        public int maxTrafficCars = 20;

        [Header("Time")]
        public float dayLengthMinutes = 20f;
        public float startHour = 9f;
    }
}
