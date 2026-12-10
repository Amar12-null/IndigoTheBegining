using System.Collections.Generic;
using UnityEngine;

namespace Indigo.Customers
{
    public class TableManager : MonoBehaviour
    {
        public static TableManager Instance { get; private set; }

        private readonly List<Table> _tables = new List<Table>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            RefreshTables();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RefreshTables()
        {
            _tables.Clear();
            _tables.AddRange(FindObjectsByType<Table>(FindObjectsInactive.Exclude));
        }

        public Table FindFreeTable()
        {
            // random free seat, so guests spread over the room instead of always filling the same chair
            int start = Random.Range(0, Mathf.Max(1, _tables.Count));
            for (int n = 0; n < _tables.Count; n++)
            {
                var t = _tables[(start + n) % _tables.Count];
                if (t != null && !t.IsOccupied) return t;
            }
            return null;
        }

        public bool HasFreeTable()
        {
            for (int i = 0; i < _tables.Count; i++)
            {
                if (_tables[i] != null && !_tables[i].IsOccupied) return true;
            }
            return false;
        }
    }
}
