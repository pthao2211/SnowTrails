using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        #if UNITY_EDITOR || DEVELOPMENT_BUILD || SNOWTRAILS_TEST_BUILD
        GameObject debugButton;
        // The Editor hides the DEBUG button unless "Snow Trails/Show Debug Button in Editor" is ticked.
        public const string ShowDebugInEditorKey="SnowTrails.ShowDebugButtonInEditor";
        static bool DebugButtonEnabled{get{
            #if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(ShowDebugInEditorKey,false);
            #else
            return true;
            #endif
        }}
        TMP_InputField debugId;
        public void OpenDebugLevels()
        {
            if(!Ready||IsMoving||modal)return;CancelBoardActions();back.Clear();modal=CreateView("restart");modal.key="debugLevels";LayoutRuntimeDialog(230,450);
            modal.Text("395:2788","TEST LEVEL");modal.Find("395:2793").gameObject.SetActive(false);
            var title=modal.Find("395:2788").GetComponent<TMP_Text>();title.enableAutoSizing=true;title.fontSizeMin=20;title.fontSizeMax=29;
            var host=SnowRoundedGraphic.Make(modal.Find("395:2794").transform.parent,"Level ID input",61,344,308,61,new Color(.95f,.99f,1),new Color(.79f,.92f,.98f),20);host.stroke=new Color(.55f,.81f,.91f);host.weight=1.5f;host.raycastTarget=true;
            debugId=host.gameObject.AddComponent<TMP_InputField>();debugId.targetGraphic=host;debugId.textViewport=SnowUiView.Rect(host.transform,"Text viewport",12,4,284,53);debugId.textComponent=SnowUiView.Label(debugId.textViewport,"",0,0,284,53,26,new Color(.04f,.13f,.34f));
            debugId.placeholder=SnowUiView.Label(debugId.textViewport,"Enter level ID",0,0,284,53,21,new Color(.36f,.49f,.62f));debugId.contentType=TMP_InputField.ContentType.IntegerNumber;debugId.keyboardType=TouchScreenKeyboardType.NumberPad;debugId.characterLimit=10;debugId.lineType=TMP_InputField.LineType.SingleLine;debugId.text=Session.Run==null?"1":Session.Run.levelId.ToString();
            modal.Text("395:2794","Enter an existing ID. Missing levels will not open.");var body=modal.Find("395:2794").GetComponent<TMP_Text>();body.fontSize=16;body.enableWordWrapping=true;
            ((RectTransform)body.transform).anchoredPosition=new Vector2(52,-420);((RectTransform)body.transform).sizeDelta=new Vector2(326,54);
            ((RectTransform)modal.Find("395:2795").transform).anchoredPosition=new Vector2(51,-492);
            ((RectTransform)modal.Find("395:2796").transform).anchoredPosition=new Vector2(222,-492);
            modal.ReplaceText("Restart","Open level");modal.ReplaceText("Cancel",IsEditorPreview?"Exit Test":"Close");
            SnowUiView.Label(host.transform.parent,IsEditorPreview?"TEST SAVE · player progress is safe":"Built-in: Lv1–Lv"+LevelCatalog.All.Count+" · custom IDs supported",38,298,354,32,14,new Color(.16f,.35f,.55f));
            var import=SnowRoundedGraphic.Make(host.transform.parent,"Import level pack",142,600,146,42,new Color(.87f,.98f,1),new Color(.56f,.85f,.96f),18);import.stroke=new Color(.55f,.81f,.91f);import.weight=1.2f;import.raycastTarget=true;var importButton=import.gameObject.AddComponent<Button>();importButton.targetGraphic=import;importButton.onClick.AddListener(ImportDebugPack);SnowUiView.Label(import.transform,"Import JSON",0,0,146,42,16,new Color(.08f,.27f,.48f));
            Refresh();StartCoroutine(FadeModal(modal));
        }
        public bool OpenDebugLevel(string input,out string error)
        {
            int id;if(!int.TryParse(input,out id)||id<1||id==int.MaxValue){error="Enter a positive whole-number level ID.";return false;}
            if(!Ready||IsMoving){error="Please wait for the current action.";return false;}
            if(!LevelCatalog.RefreshForId(id,out error))return false;
            int character=Profile.selectedCharacter;PreviewLevel(id,character);bool opened=Session.Run!=null&&Session.Run.levelId==id;
            if(!opened)error="Could not start the test level. Your player save was kept.";return opened;
        }
        void InstallDebugButton()
        {
            if(ScreenKey=="loading"||!DebugButtonEnabled){if(debugButton)debugButton.SetActive(false);return;}
            if(!debugButton)
            {
                var image=SnowRoundedGraphic.Make(canvasRoot,"Debug · test APK only",181,909,68,22,new Color(.87f,.98f,1),new Color(.56f,.85f,.96f),10);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,0);image.rectTransform.pivot=new Vector2(.5f,0);image.rectTransform.anchoredPosition=new Vector2(0,2);image.stroke=new Color(.55f,.81f,.91f);image.weight=1;image.raycastTarget=true;debugButton=image.gameObject;
                var button=debugButton.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(OpenDebugLevels);debugButton.AddComponent<SnowButtonMotion>();SnowUiView.Label(image.transform,"DEBUG",0,0,68,22,11,new Color(.05f,.20f,.39f));
            }
            debugButton.SetActive(true);debugButton.transform.SetAsLastSibling();
        }
        void DebugControl(string name)
        {
            if(name=="Button / Restart")
            {
                string error;if(!OpenDebugLevel(debugId.text,out error)){modal.Text("395:2794",error);debugId.DeactivateInputField();}
            }
            else if(name=="Button / Cancel"&&IsEditorPreview)EndPreview();else Back();
        }
        public void ImportDebugPack()
        {
            if(ModalKey!="debugLevels")return;debugId.DeactivateInputField();
            #if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var picker=new AndroidJavaClass("com.snowtrails.debug.LevelPackPicker"))picker.CallStatic("open",gameObject.name,"OnDebugLevelPack");}catch(Exception e){modal.Text("395:2794","Cannot open file picker: "+e.Message);}
            #else
            OnDebugLevelPack(GUIUtility.systemCopyBuffer);
            #endif
        }
        public void OnDebugLevelPack(string json)
        {
            if(ModalKey!="debugLevels")return;if(json=="!CANCEL!")return;
            if(json!=null&&json.StartsWith("!ERROR!")){modal.Text("395:2794",json.Substring(7));return;}
            string error;modal.Text("395:2794",LevelCatalog.ImportPack(json,out error)?"Pack imported. Enter its level ID to play.":error);
        }
        #else
        void InstallDebugButton(){}
        void DebugControl(string name){}
        #endif
    }
}
