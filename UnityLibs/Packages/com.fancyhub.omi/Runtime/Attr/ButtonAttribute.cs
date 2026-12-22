/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2024/1/24
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    public enum ButtonSizes
    {
        Small = 20,
        Medium = 26,
        Large = 34,
        Gigantic = 48,
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class ButtonAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public string Text;
        public float ButtonHeight;
        public bool Expanded;
#else
        public string Text { get => null; set { } }
        public float ButtonHeight { get => 0f; set { } }
        public bool Expanded { get => false; set { } }
#endif

        public ButtonAttribute(string text = null)
        {
#if UNITY_EDITOR
            Text = text;
            ButtonHeight = 0f;
#endif
        }

        public ButtonAttribute(ButtonSizes buttonSize)
        {
#if UNITY_EDITOR
            Text = null;
            ButtonHeight = (float)buttonSize;
#endif
        }

        public ButtonAttribute(string text, ButtonSizes buttonSize)
        {
#if UNITY_EDITOR
            Text = text;
            ButtonHeight = (float)buttonSize;
#endif
        }

        public ButtonAttribute(int buttonHeight)
        {
#if UNITY_EDITOR
            Text = null;
            ButtonHeight = buttonHeight;
#endif
        }

        public ButtonAttribute(string text, int buttonHeight)
        {
#if UNITY_EDITOR
            Text = text;
            ButtonHeight = buttonHeight;
#endif
        }
    }
}
