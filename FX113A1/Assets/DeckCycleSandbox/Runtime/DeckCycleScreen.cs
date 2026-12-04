using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Deck.Enum;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeckCycleSandbox
{
    public sealed class DeckCycleScreen : MonoBehaviour
    {
        public List<CardSo> Templates = new();
        public DeckCycleModel Model { get; private set; }
        private Font _font;
        private int _template, _generationTarget, _from, _to = 1;
        private InsertMethod _generationMethod, _insertMethod;
        private DrawMethod _drawMethod;
        private CardInstance _selected;
        private InputField _generationIndex, _count, _sourceIndex, _targetIndex;
        private Button _generateButton, _transferButton;
        private readonly Dictionary<DeckType, RectTransform> _lists = new();
        private readonly Dictionary<DeckType, Text> _titles = new();
        private Text _status;
        private readonly Queue<string> _messages = new();
        private static readonly Color Back = new(.035f,.055f,.09f), Panel = new(.075f,.105f,.16f), Accent = new(.15f,.7f,.52f);

        private void Awake()
        {
            Model = new DeckCycleModel();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build(); Refresh(); Tell("Ready. Generate cards, click a card to select it, then transfer. Indices start at 0 (bottom).");
        }

        private void Build()
        {
            var canvasObject = new GameObject("DeckCycleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900); scaler.matchWidthOrHeight = .5f;
            var root = canvasObject.GetComponent<RectTransform>();
            var background = root.gameObject.AddComponent<Image>(); background.color = Back; background.raycastTarget = false;
            var events = new GameObject("SandboxEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            Label(root,"Title","DECK CYCLE LAB",24,16,1200,38,28);
            Label(root,"Subtitle","Isolated sandbox  /  real CardInstance + LevelDeckInstance  /  no effect execution",24,57,1500,25,17);
            Label(root,"GenerateHeading","GENERATE     template                     destination                   insertion                       index          quantity",24,86,1500,22,15);
            Cycle(root,"Template",24,112,210,()=>Templates.Count == 0 ? "NO TEMPLATES" : Templates[_template].CardName,
                ()=>{if(Templates.Count>0)_template=(_template+1)%Templates.Count;});
            Cycle(root,"GenerationTarget",244,112,210,()=>DeckCycleModel.Piles[_generationTarget].ToString(),()=>_generationTarget=(_generationTarget+1)%4);
            Cycle(root,"GenerationMethod",464,112,190,()=>_generationMethod.ToString(),()=>_generationMethod=(InsertMethod)(((int)_generationMethod+1)%4));
            _generationIndex=Input(root,"GenerationIndex",664,112,95,"0");
            _count=Input(root,"Quantity",769,112,95,"3");
            _generateButton=Button(root,"Generate",874,112,155,"Generate",()=>Safely(()=>{
                if(Templates.Count==0)throw new InvalidOperationException("Assign templates in the Inspector.");
                int amount=Number(_count); int done=Model.Generate(Templates[_template],DeckCycleModel.Piles[_generationTarget],_generationMethod,Number(_generationIndex),amount);
                Tell($"Generated {done}/{amount} into {DeckCycleModel.Piles[_generationTarget]} using {_generationMethod}."); Refresh();
            }));
            Label(root,"TransferHeading","TRANSFER      source                 destination               draw method                        insert method           source index    target index",24,158,1500,22,15);
            Cycle(root,"Source",24,184,175,()=>DeckCycleModel.Piles[_from].ToString(),()=>_from=(_from+1)%4);
            Cycle(root,"Target",209,184,175,()=>DeckCycleModel.Piles[_to].ToString(),()=>_to=(_to+1)%4);
            Cycle(root,"DrawMethod",394,184,220,()=>_drawMethod.ToString(),()=>_drawMethod=(DrawMethod)(((int)_drawMethod+1)%5));
            Cycle(root,"InsertMethod",624,184,180,()=>_insertMethod.ToString(),()=>_insertMethod=(InsertMethod)(((int)_insertMethod+1)%4));
            _sourceIndex=Input(root,"SourceIndex",814,184,90,"0"); _targetIndex=Input(root,"TargetIndex",914,184,90,"0");
            _transferButton=Button(root,"Transfer",1014,184,155,"Transfer one",()=>Safely(()=>{
                bool done=Model.Transfer(DeckCycleModel.Piles[_from],DeckCycleModel.Piles[_to],_drawMethod,_insertMethod,Number(_sourceIndex),Number(_targetIndex),_selected);
                Tell(done?"Transferred one card.":"REJECTED: check source, selection, indices and distinct piles. No card moved.");Refresh();
            }));
            Button(root,"Reset",24,232,150,"Reset all",()=>{Model.Reset();_selected=null;Refresh();Tell("Reset: all piles and level membership cleared.");});
            Button(root,"Checks",184,232,260,"Run isolated checks",()=>Safely(()=>Tell(DeckCycleChecks.Run(Templates[_template]))));
            Label(root,"Legend","Click controls to cycle options. Click any card for SpecifiedCard. Cards below show TRUE internal order: BOTTOM -> TOP.",464,232,1110,32,15);
            for(int i=0;i<4;i++)
            {
                var type=DeckCycleModel.Piles[i];
                var panel=Rect(root,type.ToString(),24+i*390,282,370,480); panel.gameObject.AddComponent<Image>().color=Panel;
                _titles[type]=Label(panel,"Count",type.ToString(),14,10,235,28,20);
                Button(panel,"Shuffle",255,10,100,"Shuffle",()=>Safely(()=>{Model.Shuffle(type);Refresh();Tell($"Shuffled {type}; identities and count preserved.");}));
                Label(panel,"Order","Index 0 = bottom | last = top",14,47,340,24,14);
                var viewport=Rect(panel,"Viewport",10,78,350,390);viewport.gameObject.AddComponent<Image>().color=new Color(0,0,0,.12f);
                viewport.gameObject.AddComponent<RectMask2D>();
                var content=Rect(viewport,"Cards",0,0,350,0);
                content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.sizeDelta=Vector2.zero;
                var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=6;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
                var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
                var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
                _lists[type]=content;
            }
            _status=Label(root,"Status","",24,780,1530,104,17);
            _status.alignment=TextAnchor.UpperLeft;
        }

        private void Refresh()
        {
            foreach(var type in DeckCycleModel.Piles)
            {
                var content=_lists[type];
                foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}
                var cards=Model.Pile(type).GetAllCards();_titles[type].text=$"{type}  [{cards.Count}]";
                for(int i=0;i<cards.Count;i++)
                {
                    var card=cards[i];
                    var button=Button(content,"Card_"+Model.Id(card),0,0,350, $"[{i}]  #{Model.Id(card):000}  {card.CardName}\n{TemplatesName(card)}",()=>{_selected=card;Tell($"Selected #{Model.Id(card):000} from {type}.");Refresh();});
                    var size=button.gameObject.AddComponent<LayoutElement>();size.minHeight=62;size.preferredHeight=62;
                    button.GetComponent<Image>().color=ReferenceEquals(card,_selected)?Accent:new Color(.13f,.18f,.26f);
                }
            }
        }

        private static string TemplatesName(CardInstance card) => $"Cost {card.Cost}  |  instance reference preserved";
        public string RunUiSmoke()
        {
            Model.Reset(); _from=0;_to=1;_generationTarget=0;_generationMethod=InsertMethod.Top;_drawMethod=DrawMethod.Top;_insertMethod=InsertMethod.Top;
            _count.text="3";_generationIndex.text="0";_sourceIndex.text="0";_targetIndex.text="0";
            _generateButton.onClick.Invoke();
            if(Model.Pile(DeckType.DrawDeck).GetCardsCount()!=3)throw new Exception("Generate button failed.");
            _transferButton.onClick.Invoke();
            if(Model.Pile(DeckType.HandDeck).GetCardsCount()!=1||!_titles[DeckType.HandDeck].text.Contains("[1]"))throw new Exception("Transfer button/label failed.");
            Model.Validate();return "PASS: uGUI generate/transfer buttons and pile labels.";
        }
        private void Safely(Action action){try{action();}catch(Exception e){Tell("ERROR: "+e.Message);}}
        private void Tell(string message){_messages.Enqueue(message);while(_messages.Count>4)_messages.Dequeue();if(_status!=null)_status.text=string.Join("\n",_messages);}
        private static int Number(InputField field)=>int.TryParse(field.text,out int result)?result:throw new ArgumentException("Index/quantity must be an integer.");
        private RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;}
        private Text Label(Transform parent,string name,string text,float x,float y,float w,float h,int size)
        {var rect=Rect(parent,name,x,y,w,h);var label=rect.gameObject.AddComponent<Text>();label.font=_font;label.text=text;label.fontSize=size;label.color=new Color(.88f,.94f,1);label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;return label;}
        private Button Button(Transform parent,string name,float x,float y,float w,string text,Action action)
        {var rect=Rect(parent,name,x,y,w,34);rect.gameObject.AddComponent<Image>().color=new Color(.12f,.22f,.30f);var button=rect.gameObject.AddComponent<Button>();var label=Label(rect,"Label",text,8,0,w-16,34,16);label.alignment=TextAnchor.MiddleCenter;var labelRect=label.rectTransform;labelRect.anchorMin=Vector2.zero;labelRect.anchorMax=Vector2.one;labelRect.offsetMin=new Vector2(6,0);labelRect.offsetMax=new Vector2(-6,0);button.onClick.AddListener(()=>action());return button;}
        private void Cycle(Transform parent,string name,float x,float y,float w,Func<string> label,Action next)
        {Button button=null;button=Button(parent,name,x,y,w,label()+"  >",()=>{next();button.GetComponentInChildren<Text>().text=label()+"  >";});}
        private InputField Input(Transform parent,string name,float x,float y,float w,string value)
        {var rect=Rect(parent,name,x,y,w,34);rect.gameObject.AddComponent<Image>().color=new Color(.1f,.14f,.2f);var text=Label(rect,"Text",value,6,0,w-12,34,16);var input=rect.gameObject.AddComponent<InputField>();input.textComponent=text;input.text=value;input.characterValidation=InputField.CharacterValidation.Integer;return input;}
    }
}
