using System;
using System.Collections.Generic;

namespace SnowTrails
{
    public enum Direction { Up, Down, Left, Right }
    public enum Terrain { Ice, Rock, Home, Void }
    [Serializable] public sealed class LevelData
    {
        public int id, width, height, start, goal;
        public Terrain[] cells;
        public int[] arrows;
        public ulong food, balls;
        public Direction facing = Direction.Right;
        public string lesson;
        public string name,tutorial,difficulty,solution;
        public string chapter;
        public int Count => width * height;
        public int TotalFood => Bits.Count(food);
        public bool Inside(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;
        public int Neighbor(int cell, Direction direction)
        {
            int x = cell % width, y = cell / width;
            switch (direction) { case Direction.Up: y--; break; case Direction.Down: y++; break; case Direction.Left: x--; break; case Direction.Right: x++; break; }
            return Inside(x,y) ? y * width + x : -1;
        }
        public BoardState Initial() => new BoardState { player=start, facing=facing, food=food, balls=balls };
        public void Validate()
        {
            if (width < 2 || height < 2 || width > 6 || height > 6 || Count > 63 || cells == null || cells.Length != Count || arrows == null || arrows.Length != Count) throw new InvalidOperationException("Invalid grid in level " + id);
            if (start < 0 || start >= Count || goal < 0 || goal >= Count || cells[start] != Terrain.Ice || cells[goal] != Terrain.Home || arrows[start] != -1 || food == 0) throw new InvalidOperationException("Invalid start/goal/food in level " + id);
            int homes=0;
            for(int i=0;i<Count;i++) { if(cells[i]==Terrain.Home)homes++; if(arrows[i]<-1 || arrows[i]>3 || (arrows[i]!=-1 && cells[i]!=Terrain.Ice))throw new InvalidOperationException("Invalid arrow"); if ((Bits.Has(food,i)||Bits.Has(balls,i)) && (cells[i]!=Terrain.Ice || i==start))throw new InvalidOperationException("Invalid object placement"); }
            if (homes!=1 || (food & balls)!=0 || ((food | balls) >> Count)!=0) throw new InvalidOperationException("Invalid objects");
        }
    }
    [Serializable] public struct BoardState
    {
        public int player, moves;
        public Direction facing;
        public ulong melted, food, balls;
    }
    public static class Bits
    {
        public static ulong At(int i) => 1UL << i;
        public static bool Has(ulong set,int i) => i>=0 && (set & At(i))!=0;
        public static int Count(ulong set) { int n=0;while(set!=0){set &= set-1;n++;}return n; }
    }
    public struct MoveResult
    {
        public bool valid, won, collected, pushed, filled;
        public string reason;
        public int from, to, ballFrom, ballTo;
        public BoardState next;
    }
    public static class SnowRules
    {
        public static MoveResult TryMove(LevelData level,BoardState board,Direction direction)
        {
            MoveResult r=new MoveResult{next=board,from=board.player,to=board.player,ballFrom=-1,ballTo=-1};
            if(level.cells[board.player]==Terrain.Home) {r.reason="Already home";return r;}
            if(level.arrows[board.player]!=-1 && level.arrows[board.player]!=(int)direction){r.reason="Follow the arrow";return r;}
            int target=level.Neighbor(board.player,direction);
            if(target<0){r.reason="Edge of the ice";return r;}
            if(level.cells[target]==Terrain.Rock){r.reason="A rock blocks this way";return r;}
            if(level.cells[target]==Terrain.Void || Bits.Has(board.melted,target)){r.reason="There is no ice here";return r;}
            if(level.cells[target]==Terrain.Home && board.food!=0){r.reason="Collect all food first";return r;}
            BoardState next=board;
            if(Bits.Has(board.balls,target))
            {
                int beyond=level.Neighbor(target,direction);
                if(beyond<0 || level.cells[beyond]!=Terrain.Ice || Bits.Has(board.balls,beyond) || Bits.Has(board.food,beyond)){r.reason="The snowball cannot move";return r;}
                next.balls &= ~Bits.At(target);r.pushed=true;r.ballFrom=target;r.ballTo=beyond;
                if(Bits.Has(next.melted,beyond)){next.melted &= ~Bits.At(beyond);r.filled=true;}else next.balls |= Bits.At(beyond);
            }
            next.player=target;next.facing=direction;next.moves++;
            if(level.cells[board.player]==Terrain.Ice)next.melted |= Bits.At(board.player);
            r.collected=Bits.Has(next.food,target);next.food &= ~Bits.At(target);
            r.valid=true;r.to=target;r.next=next;r.won=target==level.goal && next.food==0;return r;
        }
        public static bool CanMove(LevelData level,BoardState board) {for(int i=0;i<4;i++)if(TryMove(level,board,(Direction)i).valid)return true;return false;}
        public static List<int> RepairCandidates(LevelData level,BoardState board)
        {
            var result=new List<int>();for(int i=0;i<4;i++){int c=level.Neighbor(board.player,(Direction)i);if(c>=0 && level.cells[c]==Terrain.Ice && Bits.Has(board.melted,c))result.Add(c);}return result;
        }
        public static bool TryRepair(LevelData level,BoardState board,int target,out BoardState next)
        { next=board;if(!RepairCandidates(level,board).Contains(target))return false;next.melted &= ~Bits.At(target);return true; }
    }
    public enum SolveStatus { Searching, Solved, NoSolution, LimitReached, Cancelled }
    public sealed class HintSolver
    {
        readonly LevelData level;
        readonly int limit;
        readonly List<Entry> nodes=new List<Entry>();
        readonly Queue<int> queue=new Queue<int>();
        readonly HashSet<Key> visited=new HashSet<Key>();
        public SolveStatus Status {get;private set;}=SolveStatus.Searching;
        public List<Direction> Path {get;private set;}
        public int Explored => nodes.Count;
        struct Entry { public BoardState state;public int parent;public Direction direction; }
        struct Key:IEquatable<Key>
        {
            public int p;public ulong m,f,b;
            public Key(BoardState s){p=s.player;m=s.melted;f=s.food;b=s.balls;}
            public bool Equals(Key k)=>p==k.p && m==k.m && f==k.f && b==k.b;
            public override bool Equals(object o)=>o is Key && Equals((Key)o);
            public override int GetHashCode(){unchecked{return (((p*397 ^ m.GetHashCode())*397 ^ f.GetHashCode())*397)^b.GetHashCode();}}
        }
        public HintSolver(LevelData level,BoardState state,int limit=120000)
        {this.level=level;this.limit=limit;nodes.Add(new Entry{state=state,parent=-1});queue.Enqueue(0);visited.Add(new Key(state));}
        public void Cancel(){if(Status==SolveStatus.Searching)Status=SolveStatus.Cancelled;}
        public SolveStatus Step(int budget=400)
        {
            if(Status!=SolveStatus.Searching)return Status;
            while(budget-->0 && queue.Count>0)
            {
                int index=queue.Dequeue();var entry=nodes[index];
                if(entry.state.player==level.goal && entry.state.food==0){Path=new List<Direction>();while(index>0){var n=nodes[index];Path.Add(n.direction);index=n.parent;}Path.Reverse();Status=SolveStatus.Solved;return Status;}
                for(int d=0;d<4;d++)
                {
                    var r=SnowRules.TryMove(level,entry.state,(Direction)d);if(!r.valid || !visited.Add(new Key(r.next)))continue;
                    if(nodes.Count>=limit){Status=SolveStatus.LimitReached;return Status;}
                    nodes.Add(new Entry{state=r.next,parent=index,direction=(Direction)d});queue.Enqueue(nodes.Count-1);
                }
            }
            if(queue.Count==0)Status=SolveStatus.NoSolution;return Status;
        }
        public static List<Direction> Solve(LevelData level,BoardState state,int limit=120000)
        {var solver=new HintSolver(level,state,limit);while(solver.Status==SolveStatus.Searching)solver.Step(2000);return solver.Status==SolveStatus.Solved?solver.Path:null;}
    }
}
