using FH;
using FH.Omi;
using FH.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game
{
    public class AppLauncher : MonoBehaviour
    {
        // Start is called before the first frame update
        void Start()
        {
            FH.Log.AutoInit();

            //if (!Application.isEditor)
            FH.DebugConnectionServer.StartServer();

            new MyUISceneMgr().Init();
            FH.UI.UIMgr.ChangeScene<UISceneExtractAsset>();

            FH.TaskQueue.Init();

            FH.UI.UIRedDotMgr.Init(FH.ELogLvl.Info);
            FH.UI.UIMgr.UpdateList += FH.UI.UIRedDotMgr.Update;

            FH.TimerMgr.Init();
            FH.UI.UIMgr.UpdateList += FH.TimerMgr.Update;
        }

        public void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Debug.Log("On Escape");

                NoticeApi.ShowMessageBox("", "Exit App?", (r) =>
                {
                    Debug.Log($"On MessageBox Result {r}");

                    if (r == EMessageBoxResult.OK)
                    {
                        Application.Quit();
                    }
                }, EMessageBoxButton.Two);
            }
#endif
        }
    }


    public class MyUISceneMgr : FH.UI.UIMgr
    {
        protected override IUIPageTagMgr CreateTagMgr()
        {
            UITagConfig config = Resources.Load<UITagConfig>("UI/Config/UITagConfig");
            if (config == null)
                return base.CreateTagMgr();

            return new UIPageTagMgr(config.Data);
        }
    }

    public class UISceneExtractAsset : FH.UI.UISceneBase
    {

        public override void OnSceneEnter(FH.UI.IUIScene lastScene)
        {
            this.OpenUI<UIExtractAssetPage>();
        }

        public override void OnUpdate()
        {
        }
    }

    public class UISceneMain : FH.UI.UISceneBase
    {
        public override void OnSceneEnter(FH.UI.IUIScene lastScene)
        {
            NoticeApi.Init();
            this.OpenUI<UIMainPage>(uiTagRule: FH.UI.EUITagRuleType.MainPage);
        }

        public override void OnUpdate()
        {
        }
    }


    public class UIScene3D : FH.UI.UISceneBase, IUITagPage
    {
        private const string CScenePath = "Assets/Scenes/3DDemoScene.unity";
        private FH.SceneRef _Scene;
        private CPtr<IResHolder> _ResHolder;
        public override void OnSceneEnter(IUIScene lastScene)
        {
            _Scene = FH.SceneMgr.LoadScene(CScenePath, UnityEngine.SceneManagement.LoadSceneMode.Single);
            this.OpenUI<UI3DSceneMainPage>(uiTagRule: EUITagRuleType.MainPage);
            _ResHolder = ResMgr.CreateHolder(false, false).CPtr();

            FH.UI.UIMgr.TagMgr?.Register(this, EUITagRuleType.Scene);
        }

        private Camera _MainCamera;
        private int _OrigCullMask;
        private bool _TagVisible = true;

        void IUITagPage.SetTagVisible(bool visible)
        {
            if (visible == _TagVisible)
                return;
            _TagVisible = visible;

            _Refresh3DSceneTagVisbile();
        }

        private void _Refresh3DSceneTagVisbile()
        {
            if (_MainCamera == null)
            {
                _MainCamera = Camera.main;
                if (_MainCamera != null)
                {
                    _OrigCullMask = _MainCamera.cullingMask;
                }
            }

            if (_MainCamera == null)
                return;
            _MainCamera.cullingMask = _TagVisible ? _OrigCullMask : 0;
        }

        private bool _Inited = false;
        public override void OnUpdate()
        {
            if (_Scene.IsDone && !_Inited)
            {
                _Inited = true;
                _Refresh3DSceneTagVisbile();

                var obj = _ResHolder.Val?.Create("Assets/Res/TestAB/TestSbpCustom.prefab");
                if (obj != null)
                {
                    obj.transform.SetParent(_Scene.SceneRoot);
                }
            }
        }

        public override void OnSceneExit(IUIScene nextScene)
        {
            FH.UI.UIMgr.TagMgr?.Unregister(this.UIElementId);
            _Scene.Unload();
            _ResHolder.Destroy();
        }
    }
}