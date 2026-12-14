/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/6/1 
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;


namespace FH.UI
{
    public enum EUIPageGroupChannel
    {
        None,
        Free,
        Stack,
        Queue,
    }

    public enum EUIViewLayer
    {
        Normal,
        Dialog,
        Top,
    }

    public enum EUITag : byte
    {
        Scene = 0,// 3D场景
        MainPage, //主界面
        FullScreen, //全屏界面
        Dialog, //普通Dialog
    }
}
