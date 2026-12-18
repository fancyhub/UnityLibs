/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using UnityEngine;
using UnityEngine.U2D;

namespace FH.BatchUI
{
    // One subscription per Unity event, independent of the number of graphics.
    internal static class BatchUIEventDispatcher
    {
        private static readonly BatchEventRegistry<BatchImage> s_Images = new BatchEventRegistry<BatchImage>();
        private static readonly BatchEventRegistry<BatchGraphic> s_AtlasGraphics = new BatchEventRegistry<BatchGraphic>();
        private static readonly BatchEventRegistry<BatchText> s_Texts = new BatchEventRegistry<BatchText>();

        static BatchUIEventDispatcher()
        {
            Canvas.preWillRenderCanvases += FlushLayouts;
            SpriteAtlasManager.atlasRegistered += OnAtlasRegistered;
            Font.textureRebuilt += OnFontTextureRebuilt;
        }

        internal static void Register(BatchImage image) { s_Images.Add(image); s_AtlasGraphics.Add(image); }
        internal static void Unregister(BatchImage image) { s_Images.Remove(image); s_AtlasGraphics.Remove(image); }
        internal static void Register(BatchImageText text) => s_AtlasGraphics.Add(text);
        internal static void Unregister(BatchImageText text) => s_AtlasGraphics.Remove(text);
        internal static void Register(BatchImageNumber number) => s_AtlasGraphics.Add(number);
        internal static void Unregister(BatchImageNumber number) => s_AtlasGraphics.Remove(number);
        internal static void Register(BatchText text) => s_Texts.Add(text);
        internal static void Unregister(BatchText text) => s_Texts.Remove(text);

        private static void FlushLayouts()
        {
            int count = s_Images.BeginDispatch();
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    BatchImage image = s_Images[i];
                    if (image != null) image.FlushLayout();
                }
            }
            finally { s_Images.EndDispatch(); }
        }

        private static void OnAtlasRegistered(SpriteAtlas atlas)
        {
            int count = s_AtlasGraphics.BeginDispatch();
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    BatchGraphic graphic = s_AtlasGraphics[i];
                    if (graphic == null) continue;
                    if (graphic is BatchImage image) image.OnAtlasRegistered(atlas);
                    else if (graphic is BatchImageText text) text.OnAtlasRegistered(atlas);
                    else if (graphic is BatchImageNumber number) number.OnAtlasRegistered(atlas);
                }
            }
            finally { s_AtlasGraphics.EndDispatch(); }
        }

        private static void OnFontTextureRebuilt(Font font)
        {
            int count = s_Texts.BeginDispatch();
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    BatchText text = s_Texts[i];
                    if (text != null) text.OnFontTextureRebuilt(font);
                }
            }
            finally { s_Texts.EndDispatch(); }
        }
    }
}
