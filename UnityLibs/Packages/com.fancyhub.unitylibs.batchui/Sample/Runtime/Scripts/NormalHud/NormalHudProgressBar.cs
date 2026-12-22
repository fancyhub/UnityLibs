/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/18
 * Title   : 
 * Desc    : 
*************************************************************************************/
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FH.BatchUI.Sample.Normal
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class NormalHudProgressBar : MonoBehaviour
    {
        public BatchImage FG;

        public void SetData(float progress)
        {
            FG.fillAmount = progress;
        }
    }
}
