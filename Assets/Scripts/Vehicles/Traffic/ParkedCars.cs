using System;
using System.Collections.Generic;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Removes legacy curbside parking props so ambient vehicles are all driven by TrafficManager.
    public sealed class ParkedCars : MonoBehaviour
    {
        public ParkingSet parking;

        void Awake()
        {
            RemoveParkedCars();
            enabled = false;
        }

        void Update()
        {
            RemoveParkedCars();
            enabled = false;
        }

        void RemoveParkedCars()
        {
            var materials = new HashSet<Material>();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (!child.name.StartsWith("Parked_", StringComparison.Ordinal)) continue;
                foreach (var renderer in child.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null) materials.Add(material);
                Destroy(child.gameObject);
            }
            foreach (var material in materials) Destroy(material);
        }
    }
}
