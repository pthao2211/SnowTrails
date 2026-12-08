using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed class SnowBoardView:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IInitializePotentialDragHandler,IPointerClickHandler
    {
        SnowGame game;
        RectTransform grid,hintLayer,actorLayer;
        Image actor;
        readonly Dictionary<int,Image> balls=new Dictionary<int,Image>();
        readonly Dictionary<int,Image> tiles=new Dictionary<int,Image>();
        readonly List<GameObject> highlights=new List<GameObject>();
        float cell,gap=4,padX,padY,boardHeight;
        Vector2 dragStart;
        bool dragActive;
        public bool Busy {get;private set;}
        public float CellSize=>cell;
        public Vector2 BoardSize=>new Vector2(406,boardHeight);
        public void Setup(SnowGame owner)
        {
            game=owner;var l=game.Session.Level;var root=(RectTransform)transform;
            boardHeight=l.height<=4?338:l.height==5?350:374;root.sizeDelta=new Vector2(406,boardHeight);root.anchoredPosition=new Vector2(12,l.height<=4?-305:-286);
            cell=Mathf.Min((386-gap*(l.width-1))/l.width,(boardHeight-24-gap*(l.height-1))/l.height);
            padX=(406-l.width*cell-(l.width-1)*gap)/2;padY=(boardHeight-10-l.height*cell-(l.height-1)*gap)/2;
            foreach(var e in GetComponentsInChildren<SnowUiElement>())
            {
                string key=e.sourceId=="366:33"?"board-depth":e.sourceId=="366:34"?"board-rim":e.sourceId=="366:35"?"board-well":null;
                if(key==null)continue;var im=e.GetComponent<Image>();if(im){im.sprite=SnowArt.Sliced(key,42);im.type=Image.Type.Sliced;}
                var r=(RectTransform)e.transform;float inset=e.sourceId=="366:35"?7:0;r.anchoredPosition=new Vector2(inset,e.sourceId=="366:33"?-10:-inset);r.sizeDelta=new Vector2(406-inset*2,boardHeight-(e.sourceId=="366:33"?10:inset*2));
            }
            var hit=GetComponent<Image>();if(!hit)hit=gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            grid=SnowUiView.Rect(transform,"Runtime Grid",0,0,406,boardHeight);hintLayer=SnowUiView.Rect(transform,"Hint route",0,0,406,boardHeight);actorLayer=SnowUiView.Rect(transform,"Moving character",0,0,406,boardHeight);
            actor=SnowUiView.Image(actorLayer,"Player",null,0,0,cell*.92f,cell*.92f,true);actor.rectTransform.pivot=new Vector2(.5f,0);Render();
        }
        Vector2 Top(int i)=>new Vector2(padX+i%game.Session.Level.width*(cell+gap),padY+i/game.Session.Level.width*(cell+gap));
        public Vector2 Center(int i){var p=Top(i);return new Vector2(p.x+cell/2,-p.y-cell/2);}
        Vector2 Feet(int i){var p=Top(i);return new Vector2(p.x+cell/2,-p.y-cell*.97f);}
        static void Clear(Transform parent){foreach(Transform t in parent){t.gameObject.SetActive(false);Destroy(t.gameObject);}}
        public void Render()
        {
            Clear(grid);balls.Clear();tiles.Clear();highlights.Clear();var l=game.Session.Level;var state=game.Session.Board;int ch=game.Session.Run.character;
            for(int i=0;i<l.Count;i++)
            {
                var p=Top(i);bool empty=l.cells[i]==Terrain.Void||Bits.Has(state.melted,i);
                tiles[i]=SnowUiView.Image(grid,"Cell "+i,SnowArt.Get(empty?"tile-empty":"tile-ice"),p.x,p.y,cell,cell);
                if(l.cells[i]==Terrain.Rock)SnowUiView.Image(grid,"Rock "+i,SnowArt.Icon("Rock"),p.x+cell*.03f,p.y-cell*.02f,cell*.94f,cell*1.01f,true);
                if(!empty&&l.arrows[i]>=0){var a=SnowUiView.Label(grid,new[]{"↑","↓","←","→"}[l.arrows[i]],p.x+cell*.16f,p.y+cell*.13f,cell*.68f,cell*.68f,cell*.47f,new Color(.05f,.35f,.62f));a.fontStyle=TMPro.FontStyles.Bold;}
                if(Bits.Has(state.food,i))SnowUiView.Image(grid,"Food "+i,SnowArt.Icon(ch==1?"Carrot":"Fish"),p.x+cell*.14f,p.y+cell*.13f,cell*.74f,cell*.74f,true);
                if(l.cells[i]==Terrain.Home)SnowUiView.Image(grid,"Home "+i,SnowArt.Icon(ch==0?"PenguinHome":ch==1?"RabbitHome":"SealHome"),p.x+cell*.02f,p.y+cell*.02f,cell*.96f,cell*.96f,true);
                if(Bits.Has(state.balls,i))balls[i]=SnowUiView.Image(grid,"Snowball "+i,SnowArt.Icon("Snowball"),p.x+cell*.12f,p.y+cell*.12f,cell*.76f,cell*.76f,true);
            }
            actor.sprite=SnowArt.Animal(ch,state.facing);actor.rectTransform.anchoredPosition=Feet(state.player);actor.color=Color.white;actor.rectTransform.localScale=Vector3.one;
            DrawHint();SetRepairTargets(game.RepairMode?SnowRules.RepairCandidates(l,state):null);
        }
        public void SetRepairTargets(List<int> cells)
        {
            foreach(var h in highlights)if(h){h.SetActive(false);Destroy(h);}highlights.Clear();if(cells==null)return;
            for(int i=0;i<game.Session.Level.width*game.Session.Level.height;i++)if(!cells.Contains(i))
            {var p=Top(i);var dim=SnowUiView.Image(grid,"Repair dim "+i,SnowArt.Get("tile-ice"),p.x,p.y,cell,cell);dim.color=new Color(.02f,.12f,.26f,.38f);highlights.Add(dim.gameObject);}
            foreach(int i in cells){var p=Top(i);var im=SnowUiView.Image(grid,"Repair target "+i,SnowArt.Get("tile-ice"),p.x+2,p.y+2,cell-4,cell-4);im.color=new Color(.4f,1,.8f,.58f);highlights.Add(im.gameObject);
                var ring=SnowRoundedGraphic.Make(grid,"Repair target glow "+i,p.x+1,p.y+1,cell-2,cell-2,Color.clear,Color.clear,cell*.20f);ring.weight=2.5f;ring.gameObject.AddComponent<SnowTargetPulse>().reduced=game.Profile.reducedMotion;highlights.Add(ring.gameObject);}
        }
        public void DrawHint()
        {
            Clear(hintLayer);if(!game.HintVisible||game.Session.Run.hint==null)return;int p=game.Session.Board.player;var s=game.Session.Board;
            for(int i=game.Session.Run.hintCursor;i<game.Session.Run.hint.Count;i++)
            {
                var m=SnowRules.TryMove(game.Session.Level,s,game.Session.Run.hint[i]);if(!m.valid)break;Vector2 a=Center(p),b=Center(m.to),delta=b-a;
                int dots=Mathf.Max(3,Mathf.FloorToInt(delta.magnitude/12));for(int d=0;d<dots;d++){var v=Vector2.Lerp(a,b,(d+.25f)/dots);bool horizontal=Mathf.Abs(delta.x)>Mathf.Abs(delta.y);var im=SnowUiView.Image(hintLayer,"Gold dash",null,v.x,-v.y,horizontal?6:3.5f,horizontal?3.5f:6);im.color=new Color(1,.77f,.13f);}
                if(m.pushed)SnowUiView.Label(hintLayer,"PUSH",a.x-cell*.3f,-a.y+cell*.1f,cell*.6f,14,9,new Color(.6f,.3f,.05f));p=m.to;s=m.next;
            }
        }
        public IEnumerator Move(MoveResult move)
        {
            Busy=true;Render();actor.sprite=SnowArt.Animal(game.Session.Run.character,move.next.facing);Vector2 from=Feet(move.from),to=Feet(move.to);float duration=game.Profile.reducedMotion ? .07f : .20f;
            var source=Top(move.from);var fade=SnowUiView.Image(grid,"Melting ice",SnowArt.Get("tile-ice"),source.x,source.y,cell,cell);
            Image ball=null;if(move.pushed){if(balls.ContainsKey(move.ballTo))balls[move.ballTo].enabled=false;var p=Top(move.ballFrom);ball=SnowUiView.Image(actorLayer,"Pushed snowball",SnowArt.Icon("Snowball"),p.x+cell*.12f,p.y+cell*.12f,cell*.76f,cell*.76f,true);}
            Image frozen=null;if(move.filled){tiles[move.ballTo].sprite=SnowArt.Get("tile-empty");var target=Top(move.ballTo);frozen=SnowUiView.Image(grid,"Ice forming on landing",SnowArt.Get("tile-ice"),target.x,target.y,cell,cell);frozen.color=new Color(1,1,1,0);}
            Image food=null;Vector2 foodStart=Vector2.zero,foodEnd=Vector2.zero;
            if(move.collected){var p=Top(move.to);food=SnowUiView.Image(actorLayer,"Collected food",SnowArt.Icon(game.Session.Run.character==1?"Carrot":"Fish"),p.x+cell*.15f,p.y+cell*.15f,cell*.7f,cell*.7f,true);foodStart=food.rectTransform.anchoredPosition;var obj=game.ObjectiveIcon;foodEnd=obj?(Vector2)actorLayer.InverseTransformPoint(obj.position):foodStart+Vector2.up*90;}
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration)
            {
                float eased=t*t*(3-2*t);var p=Vector2.Lerp(from,to,eased);if(!game.Profile.reducedMotion&&game.Session.Run.character!=2)p.y+=Mathf.Sin(t*Mathf.PI)*cell*.07f;actor.rectTransform.anchoredPosition=p;fade.color=new Color(1,1,1,1-eased);if(frozen)frozen.color=new Color(1,1,1,Mathf.Clamp01((t-.65f)/.35f));
                if(ball){var a=Top(move.ballFrom);var b=Top(move.ballTo);ball.rectTransform.anchoredPosition=Vector2.Lerp(new Vector2(a.x+cell*.12f,-a.y-cell*.12f),new Vector2(b.x+cell*.12f,-b.y-cell*.12f),eased);if(move.filled){ball.color=new Color(1,1,1,1-eased*.8f);ball.rectTransform.localScale=Vector3.one*(1-eased*.65f);}}
                if(food){food.rectTransform.anchoredPosition=Vector2.Lerp(foodStart,game.Profile.reducedMotion?foodStart:foodEnd,eased);food.rectTransform.localScale=Vector3.one*(1-.6f*eased);food.color=new Color(1,1,1,1-eased*.8f);}yield return null;
            }
            actor.rectTransform.anchoredPosition=to;if(frozen){tiles[move.ballTo].sprite=SnowArt.Get("tile-ice");Destroy(frozen.gameObject);}Destroy(fade.gameObject);if(food)Destroy(food.gameObject);if(ball)Destroy(ball.gameObject);if(!move.filled&&balls.ContainsKey(move.ballTo))balls[move.ballTo].enabled=true;
            if(move.won){for(float t=0;t<1;t+=Time.unscaledDeltaTime/(game.Profile.reducedMotion ? .05f : .17f)){actor.color=new Color(1,1,1,1-t);actor.rectTransform.localScale=Vector3.one*(1-.25f*t);yield return null;}}
            actor.rectTransform.localScale=Vector3.one;Busy=false;
        }
        public IEnumerator Restored(int fromCell=-1,int repairedCell=-1)
        {
            Busy=true;Render();Vector2 target=actor.rectTransform.anchoredPosition,from=fromCell>=0?Feet(fromCell):target;
            Image restored=repairedCell>=0?tiles[repairedCell]:null;
            float duration=game.Profile.reducedMotion ? .05f : .17f;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration)
            {
                float ease=t*t*(3-2*t);actor.rectTransform.anchoredPosition=Vector2.Lerp(from,target,ease);
                if(fromCell>=0&&!game.Profile.reducedMotion)actor.rectTransform.anchoredPosition+=Vector2.up*Mathf.Sin(t*Mathf.PI)*cell*.04f;
                if(restored)restored.color=new Color(1,1,1,.4f+.6f*ease);yield return null;
            }
            actor.rectTransform.anchoredPosition=target;if(restored)restored.color=Color.white;Busy=false;
        }
        public IEnumerator Blocked(){if(Busy)yield break;Busy=true;var start=actor.rectTransform.anchoredPosition;if(!game.Profile.reducedMotion)for(float t=0;t<1;t+=Time.unscaledDeltaTime/.15f){actor.rectTransform.anchoredPosition=start+Vector2.right*Mathf.Sin(t*Mathf.PI*4)*2.5f*(1-t);yield return null;}actor.rectTransform.anchoredPosition=start;Busy=false;}
        public void OnPointerClick(PointerEventData e)
        {
            if(game.EditorRunningChecks||!game.RepairMode||e.dragging)return;Vector2 p;if(!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out p))return;
            int x=Mathf.FloorToInt((p.x-padX)/(cell+gap)),y=Mathf.FloorToInt((-p.y-padY)/(cell+gap));if(game.Session.Level.Inside(x,y))game.RepairTile(y*game.Session.Level.width+x);
        }
        public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
        public void OnBeginDrag(PointerEventData e)
        {
            dragActive=game&&!game.EditorRunningChecks&&!game.RepairMode&&!Busy&&game.ModalKey==null&&!game.Session.Won;
            if(dragActive)dragStart=e.position;
        }
        // EventSystem only dispatches Begin/EndDrag to objects implementing IDragHandler.
        // Movement is committed once on release, so a long swipe still moves one tile.
        public void OnDrag(PointerEventData e){}
        public static bool TrySwipe(Vector2 delta,float minimum,out Direction direction)
        {
            direction=Direction.Up;
            float x=Mathf.Abs(delta.x),y=Mathf.Abs(delta.y);
            if(delta.sqrMagnitude<minimum*minimum||Mathf.Max(x,y)<Mathf.Min(x,y)*1.4f)return false;
            direction=x>y?(delta.x>0?Direction.Right:Direction.Left):(delta.y>0?Direction.Up:Direction.Down);return true;
        }
        public void OnEndDrag(PointerEventData e)
        {
            bool started=dragActive;dragActive=false;
            if(!started||game.EditorRunningChecks||game.RepairMode)return;
            Direction direction;if(TrySwipe(e.position-dragStart,Mathf.Max(16,Screen.width*.035f),out direction))game.Attempt(direction);
        }
    }
}
