/*
╔═ BadNames.cs ═════════════════════════════════════════════════════════════════════════
║  samples · naming rules
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Clickable       interface
║      SampleLook      ScriptableObject
║      SampleSettings  ScriptableObject
║      BadNames        class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using UnityEngine;

namespace Driftward.UI
{
    public interface Clickable // expect: interface-prefix, one-class-per-file
    {
        void Click(); // expect: method-verb
    }

    public class SampleLook : ScriptableObject // expect: type-suffix
    {
        public BadNames owner;
    }

    public class SampleSettings : ScriptableObject
    {
        public BadNames owner;
    }

    public class BadNames : Clickable
    {
        private bool visible; // expect: bool-prefix
        private bool isReady;
        private string buildingId; // expect: acronym-caps
        private RectTransform rowRt; // expect: full-words

        public event Action OnClosed; // expect: event-name
        public event Action Closed;

        public bool Ready => isReady; // expect: bool-prefix

        public bool ShouldShow => visible;

        public void Click() // expect: method-verb
        {
            Closed += HandleClosed; // expect: handler-name
            Closed += OnPanelClosed;
            Closed += () => visible = false;
        }

        public bool Visible(int id) // expect: bool-prefix, method-verb
        {
            Func<int, int> twice = n => n + n;
            int c = twice(id); // expect: full-words
            return c > 0;
        }

        public void ShowHud(GameObject go) // expect: acronym-caps, full-words
        {
            try
            {
                go.SetActive(true);
            }
            catch (Exception e) // expect: full-words
            {
                Debug.LogException(e);
            }
        }

        public override string ToString()
        {
            return buildingId + rowRt;
        }

        private void HandleClosed() // expect: method-verb
        {
        }

        private void OnPanelClosed()
        {
        }
    }
}
