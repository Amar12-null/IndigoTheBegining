using System.Collections.Generic;
using UnityEngine;
using Indigo.Customers;

namespace Indigo.Game
{
    /// <summary>
    /// Gives each seating area of the café its own look: seats that stand close together form a zone and each zone gets
    /// its own upholstery colour. Runs at start, changes no assets (property blocks only).
    /// </summary>
    public class SeatingZones : MonoBehaviour
    {
        [Tooltip("Seats closer than this (metres) belong to the same zone.")]
        public float linkDistance = 2.6f;

        [Tooltip("Name of the upholstery renderer inside each chair.")]
        public string upholsteryName = "layer 2";

        public Color[] upholstery =
        {
            new Color(0.65f, 0.37f, 0.20f), // terracotta (the original)
            new Color(0.18f, 0.42f, 0.44f), // teal
            new Color(0.80f, 0.58f, 0.16f), // mustard
            new Color(0.42f, 0.52f, 0.33f), // sage
            new Color(0.50f, 0.26f, 0.38f), // plum
        };

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            var seats = new List<Table>(FindObjectsByType<Table>(FindObjectsInactive.Exclude));
            seats.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x)); // stable colour order
            var zones = Cluster(seats);
            var mpb = new MaterialPropertyBlock();
            for (int z = 0; z < zones.Count; z++)
            {
                var color = upholstery[z % upholstery.Length];
                foreach (var seat in zones[z])
                {
                    foreach (var r in seat.GetComponentsInChildren<Renderer>())
                    {
                        if (r.name != upholsteryName) continue;
                        r.GetPropertyBlock(mpb);
                        mpb.SetColor(BaseColor, color);
                        r.SetPropertyBlock(mpb);
                    }
                }
            }
        }

        List<List<Table>> Cluster(List<Table> seats)
        {
            var zones = new List<List<Table>>();
            var done = new HashSet<Table>();
            foreach (var s in seats)
            {
                if (done.Contains(s)) continue;
                var zone = new List<Table> { s };
                done.Add(s);
                for (int i = 0; i < zone.Count; i++) // flood fill: single-link clustering
                    foreach (var o in seats)
                        if (!done.Contains(o) && Vector3.Distance(zone[i].transform.position, o.transform.position) < linkDistance)
                        {
                            zone.Add(o);
                            done.Add(o);
                        }
                zones.Add(zone);
            }
            return zones;
        }
    }
}
