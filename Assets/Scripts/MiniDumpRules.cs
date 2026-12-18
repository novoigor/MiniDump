using System;

namespace MiniDump
{
    // Игровые правила не зависят от Unity: их можно проверить отдельно от кадра и ввода.
    public sealed class CleanupRules
    {
        public readonly struct Item
        {
            public readonly string Name;
            public readonly int Traction, Weight, Value;
            public Item(string name, int traction, int weight, int value)
            {
                Name = name; Traction = traction; Weight = weight; Value = value;
            }
        }

        public static readonly Item[] Items = {
            new Item("Бумага", 1, 1, 2), new Item("Фантик", 1, 1, 2),
            new Item("Банка", 2, 2, 4), new Item("Бутылка", 2, 2, 4),
            new Item("Коробка", 3, 3, 7)
        };

        // Порядок: бумага, фантик, банка, бутылка, коробка.
        public static readonly int[][] Counts = {
            new[] { 19, 17, 0, 0, 0 },
            new[] { 10, 11, 12, 12, 0 },
            new[] { 9, 8, 11, 10, 18 }
        };

        public static readonly string[] Names = { "Двор", "Парковка", "Площадка переработки" };
        static readonly int[] Capacities = { 8, 14, 23 };
        static readonly int[] PullPrice = { 24, 76 };
        static readonly int[] CapacityPrice = { 16, 44 };

        public int Stage { get; private set; }
        public int Funds { get; private set; }
        public int Load { get; private set; }
        public int PendingValue { get; private set; }
        public int Traction { get; private set; } = 1;
        public int Tank { get; private set; } = 1;
        public int Collected { get; private set; }
        public int Total { get; private set; }
        public int DeliveredValue { get; private set; }
        public int Capacity => Capacities[Tank - 1];
        public float Radius => 1.12f + (Traction - 1) * .32f;
        public int PullCost => Traction < 3 ? PullPrice[Traction - 1] : 0;
        public int TankCost => Tank < 3 ? CapacityPrice[Tank - 1] : 0;
        public bool Clear => Collected == Total && Load == 0;
        public bool Final => Clear && Stage == Counts.Length - 1;

        public CleanupRules() { LoadStage(0); }
        void LoadStage(int stage)
        {
            Stage = stage; Collected = 0; Load = 0; PendingValue = 0; Total = 0;
            foreach (int count in Counts[stage]) Total += count;
        }

        public bool CanCollect(int kind)
        {
            Item info = Items[kind];
            return Traction >= info.Traction && Load + info.Weight <= Capacity;
        }

        public bool TryCollect(int kind)
        {
            if (kind < 0 || kind >= Items.Length || Collected >= Total || !CanCollect(kind)) return false;
            Item info = Items[kind];
            Collected++; Load += info.Weight; PendingValue += info.Value;
            return true;
        }

        public int Unload()
        {
            int value = PendingValue;
            Funds += value; DeliveredValue += value; Load = 0; PendingValue = 0;
            return value;
        }

        public bool TryUpgrade(bool pull)
        {
            int cost = pull ? PullCost : TankCost;
            if (cost == 0 || Funds < cost) return false;
            Funds -= cost;
            if (pull) Traction++; else Tank++;
            return true;
        }

        public bool TryNext()
        {
            if (!Clear || Final) return false;
            LoadStage(Stage + 1);
            return true;
        }
    }
}
