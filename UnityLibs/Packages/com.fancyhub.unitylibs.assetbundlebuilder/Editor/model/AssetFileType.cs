/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17 
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    /// <summary>
    /// Asset Object Resource Type
    /// </summary>
    public enum EAssetFileType
    {
        none = 0,

        gameobject = 1,
        text,

        /// <summary>
        /// Texture , *.png,*.tga,*.jpg,*.dds
        /// 名字一样，后缀名不一样，加载的结果可能不是你想要的
        /// 比如：a.png,a.jpg, 加载的时候，可能会加载a.jpg，得不到你想要的a.png
        /// 所以在一个目录里面，名字最好不一样
        /// </summary>
        texture, // Texture, *.png,*.tga,

        /// <summary>
        /// spriteatlasv2
        /// </summary>
        atlas,

        /// <summary>
        /// ScriptableObject, *.asset
        /// </summary>
        script_obj,

        /// <summary>
        /// AudioClip, *.wav,*.ogg,在同一个目录下，不要出现名字中仅仅后缀不一样的两个文件，比如a.wav,a.ogg
        /// </summary>
        audio,


        video,

        /// <summary>
        /// Font, *.ttf
        /// </summary>
        font,

        /// <summary>
        /// Mesh, *.mesh
        /// </summary>
        mesh,

        /// <summary>
        /// Material,*.mat
        /// </summary>
        material,

        /// <summary>
        /// Shader, *.shader
        /// </summary>
        shader,

        /// <summary>
        /// *.shadervariants
        /// </summary>
        shader_var_collection,

        /// <summary>
        /// AnimationClip, *.anim
        /// </summary>
        animation,

        /// <summary>
        /// RuntimeAnimatorController, *.controller
        /// </summary>
        anim_controller,

        /// <summary>
        /// RuntimeAnimatorController, *.overrideController
        /// </summary>
        anim_overridecontroller,

        /// <summary>
        /// 目前只在编辑器模式下使用
        /// 因为不能loadAsset的类型为 scene
        /// </summary>
        scene,


        anim_mask,

        compute,

        giparams,

        shadergraph,
        terrainlayer,
        mixer,          //音频的混合资源
    }

    public static class AssetFileType
    {
        private static Dictionary<string, EAssetFileType> _dict = new Dictionary<string, EAssetFileType>()
        {
            {".prefab", EAssetFileType.gameobject },
            {".fbx", EAssetFileType.gameobject },
            {".obj", EAssetFileType.gameobject },

            {".mask", EAssetFileType.anim_mask },

            {".asset", EAssetFileType.script_obj },
            {".playable", EAssetFileType.script_obj },
            {".signal" , EAssetFileType.script_obj }, //Timeline, SignalAsset

            {".unity", EAssetFileType.scene },

            {".anim", EAssetFileType.animation },
            {".controller", EAssetFileType.anim_controller },
            {".overridecontroller", EAssetFileType.anim_overridecontroller },

            {".ogg", EAssetFileType.audio },
            {".mp3", EAssetFileType.audio },
            {".wav", EAssetFileType.audio },

            {".mp4", EAssetFileType.video },

            {".mat", EAssetFileType.material },
            {".cginc", EAssetFileType.shader },
            {".shader", EAssetFileType.shader },
            {".shadergraph", EAssetFileType.shadergraph },
            {".terrainlayer", EAssetFileType.terrainlayer },

            {".compute", EAssetFileType.compute },
            {".shadervariants", EAssetFileType.shader_var_collection },

            {".png", EAssetFileType.texture },
            {".tga", EAssetFileType.texture },
            {".jpg", EAssetFileType.texture },
            {".jpeg", EAssetFileType.texture },
            {".tif", EAssetFileType.texture },
            {".exr", EAssetFileType.texture },
            {".hdr", EAssetFileType.texture },
            {".cubemap", EAssetFileType.texture },
            {".bmp", EAssetFileType.texture },
            {".psd", EAssetFileType.texture },
            {".dds", EAssetFileType.texture },
            {".rendertexture", EAssetFileType.texture },

            {".txt", EAssetFileType.text },
            {".xml", EAssetFileType.text },
            {".bytes", EAssetFileType.text },
            {".json", EAssetFileType.text },
            {".csv", EAssetFileType.text },

            {".ttf", EAssetFileType.font },
            {".otf", EAssetFileType.font },
            {".fontsettings", EAssetFileType.font },

            {".mesh", EAssetFileType.mesh },

            {".giparams", EAssetFileType.giparams },

            {".mixer", EAssetFileType.mixer },
            {".spriteatlasv2",EAssetFileType.atlas  },
            {".spriteatlas",EAssetFileType.atlas  },
        };

        public static EAssetFileType GetFileType(string path)
        {
            string file_ext = System.IO.Path.GetExtension(path);
            file_ext = file_ext.ToLower();

            bool succ = _dict.TryGetValue(file_ext, out EAssetFileType ret);
            if (succ)
                return ret;
            return EAssetFileType.none;
        }
    }
}
