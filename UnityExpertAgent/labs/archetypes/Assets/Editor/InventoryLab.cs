using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityExpertLab
{
    // Detached UI Toolkit tree. Exercise selection and commitment independently of rendering.
    public static class InventoryLab
    {
        sealed class Tank
        {
            public readonly string Id;
            public readonly string Name;
            public readonly int Minutes;

            public Tank(string id, string name, int minutes)
            {
                Id = id;
                Name = name;
                Minutes = minutes;
            }
        }

        sealed class GearPanel : VisualElement
        {
            public readonly VisualElement Rows = new VisualElement();
            public readonly Label Preview = new Label();
            public readonly Label Equipped = new Label();
            public readonly Button Apply;
            Tank equipped;
            Tank selected;
            Tank[] items = Array.Empty<Tank>();

            public GearPanel(Tank initial)
            {
                equipped = initial;
                Apply = new Button(Confirm) { text = "Equip tank" };
                Add(Equipped);
                Add(Rows);
                Add(Preview);
                Add(Apply);
            }

            public void Show(params Tank[] tanks)
            {
                items = tanks;
                Rows.Clear();
                foreach (var tank in tanks)
                    Rows.Add(new Button(() => Select(tank.Id)) { name = tank.Id });
                Select(selected?.Id ?? equipped.Id);
            }

            public void Select(string id)
            {
                selected = Array.Find(items, tank => tank.Id == id);
                if (selected == null && items.Length > 0)
                    selected = items[0];
                for (int i = 0; i < items.Length; i++)
                {
                    var row = (Button)Rows[i];
                    bool current = items[i] == selected;
                    row.EnableInClassList("selected", current);
                    row.text = current ? "> " + items[i].Name : items[i].Name;
                }
                Equipped.text = "Equipped: " + equipped.Name;
                Apply.SetEnabled(selected != null && selected.Id != equipped.Id);
                Preview.text = selected == null ? "No matching tanks" :
                    $"Air time: {selected.Minutes} min ({selected.Minutes - equipped.Minutes:+0;-0;0} min)";
            }

            public void Confirm()
            {
                if (selected == null)
                    return;
                equipped = selected;
                Select(equipped.Id);
            }
        }

        public static void Run()
        {
            var reef = new Tank("reef", "Reef", 12);
            var trench = new Tank("trench", "Trench", 20);
            var bay = new Tank("bay", "Bay", 15);
            var panel = new GearPanel(reef);
            panel.Show(reef, trench, bay);
            panel.Select("trench");
            panel.Show(bay, reef, new Tank("trench", "Trench", 20));
            var highlight = (Button)panel.Rows[2];
            var previous = (Button)panel.Rows[1];
            if (highlight.text != "> Trench" || !highlight.ClassListContains("selected") ||
                previous.text != "Reef" || previous.ClassListContains("selected") ||
                panel.Preview.text != "Air time: 20 min (+8 min)" ||
                panel.Equipped.text != "Equipped: Reef" || !panel.Apply.enabledSelf)
                throw new InvalidOperationException("Reordering lost the highlighted tank or committed the preview.");

            panel.Confirm();
            panel.Show(reef);
            if (panel.Equipped.text != "Equipped: Trench" || panel.Preview.text != "Air time: 12 min (-8 min)" ||
                ((Button)panel.Rows[0]).text != "> Reef")
                throw new InvalidOperationException("Filter fallback changed the equipped tank or lost the delta.");

            panel.Show();
            panel.Confirm();
            if (panel.Rows.childCount != 0 || panel.Apply.enabledSelf || panel.Preview.text != "No matching tanks" ||
                panel.Equipped.text != "Equipped: Trench")
                throw new InvalidOperationException("Empty inventory retained an applicable preview.");
            panel.Show(reef, trench);
            if (((Button)panel.Rows[1]).text != "> Trench" || panel.Apply.enabledSelf)
                throw new InvalidOperationException("Restoring the list lost the equipped tank.");
            Debug.Log("UNITY_EXPERT_INVENTORY_PASS selected=trench preview=+8 filtered=-8 empty=disabled restored=trench");
        }
    }
}
