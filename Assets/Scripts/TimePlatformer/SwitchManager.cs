using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimePlatformer
{
    public enum SwitchColor
    {
        Red,
        Blue,
        Green,
        Yellow
    }

    public class SwitchManager : MonoBehaviour
    {
        public static SwitchManager Instance { get; private set; }

        // States: true = ON (Pressed), false = OFF
        private Dictionary<SwitchColor, bool> _switchStates = new Dictionary<SwitchColor, bool>();

        // Event: Color, NewState
        public event Action<SwitchColor, bool> OnSwitchStateChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                // Persistent across scenes? 
                // Creating as a singleton but attached to TimeManager or separate?
                // For now, standard singleton logic. 
                // Assuming it lives in the Gameplay scene alongside TimeManager.
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // Initialize defaults
            foreach (SwitchColor color in Enum.GetValues(typeof(SwitchColor)))
            {
                _switchStates[color] = false;
            }
        }

        private void OnDestroy()
        {
             if (Instance == this) Instance = null;
        }

        public bool GetState(SwitchColor color)
        {
            if (_switchStates.ContainsKey(color)) return _switchStates[color];
            return false;
        }

        public void SetState(SwitchColor color, bool state)
        {
            if (_switchStates.ContainsKey(color) && _switchStates[color] == state) return;

            _switchStates[color] = state;
            OnSwitchStateChanged?.Invoke(color, state);
            Debug.Log($"Switch {color} set to {state}");
        }

        public void ToggleState(SwitchColor color)
        {
            SetState(color, !GetState(color));
        }

        public void ResetAll()
        {
            // Debug/Level option
            var keys = new List<SwitchColor>(_switchStates.Keys);
            foreach (var key in keys)
            {
                SetState(key, false);
            }
        }
    }
}
