using UnityEngine;
using BitField;
using System.Collections;
using System.Collections.Generic;
using static Helpers2D.Helpers2D;
using System.Threading.Tasks;
using RogueSharp;
using Unity.VisualScripting;
using System;
using System.Linq;
using UnityEngine.Tilemaps;

namespace CellularAutomata
{
    public class CellularAutomata : MonoBehaviour
    {
        static internal BitField.BitField Grid;
        static internal BitField.BitField BufferGrid;
        static internal BitField.BitField Pheremones;
        internal enum WRITE_GRID
        {
            GRID,
            BUFFER
        }
        static internal WRITE_GRID CurrentGrid;
        public CellularAutomataSettings sett;
        private static float CancelRuleChance = 0f;
        private static float AntChanceOfEarlyStop{get; set;}
        private static int frame = 0;
        private List<Rule> Rules = new();
        private static List<Ant> Ants = new();
        private float timer;
        private static ConcurrentRandom.ConcurrentRandom random;
        public Tile white;
        public Tile black;
        public Tile red;
        public Tilemap cellMap;
        void Start()
        {
            sett.intialFlag = true;
            sett.playing = false;
            sett.Reset();
            Restart();
        }

        void Restart()
        {
            CancelRuleChance = 0f;
            frame = 0;
            Rules = new();
            Ants = new();
            sett.decayRate = sett.baseDecayRate;

            AntChanceOfEarlyStop = sett.antChanceOfEarlyStop;
            random = new(sett.seed);
            timer = 1f / sett.fps;
            CurrentGrid = WRITE_GRID.BUFFER;
            Grid = new BitField.BitField(sett.Height, sett.Width, sett.fillBorder ? 1u : 0u);
            Pheremones = new(Grid);
            RandomStart();
            BufferGrid = new(Grid);
            Rules.Add(new(ConwaysRuleDead));
            Rules.Add(new(ConwaysRuleLive));
            Rules.Add(new(PheremoneRule));
            for (int i = 0; i < sett.numberOfAnts; i++)
            {
                float rand = random.Next("ant"+(i.ToString()+sett.seed), 0, 10_000) / 10_000f;
                Ant.ALLOWED_TURNS turn;
                bool forceTurn = false;
                switch (rand)
                {
                    case var a when a < sett.percentNormalAnts:
                        turn = Ant.ALLOWED_TURNS.ALL;
                        break;
                    case var b when b < sett.percentNormalAnts + sett.percentOnlyTurnAnts:
                        turn = Ant.ALLOWED_TURNS.ALWAYS_TURN;
                        break;
                    case var c when c < sett.percentNormalAnts + sett.percentOnlyTurnAnts + sett.percentLeftAnts:
                        turn = Ant.ALLOWED_TURNS.LEFT;
                        forceTurn = sett.forceLeftAnts;
                        break;
                    case var d when d < sett.percentNormalAnts + sett.percentOnlyTurnAnts + sett.percentLeftAnts + sett.percentRightAnts:
                    default:
                        turn = Ant.ALLOWED_TURNS.RIGHT;
                        forceTurn = sett.forceRightAnts;
                        break;
                }
                Ants.Add(new Ant(
                        new Vector2(random.Next(sett.seed.ToString() + i, 1, (int) sett.Width + 1),
                                    random.Next(i + sett.seed.ToString(), 1, (int) sett.Height + 1)),
                                    sett,
                                    turn,
                                    forceTurn));
            }
        }

        void RandomStart()
        {
            // Parallel.ForEach(IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1), pair =>
            foreach (var pair in IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1))
            {
                float rand = random.Next((pair.ToString()+sett.seed), 0, 10_000) / 10_000f;
                
                if (rand < sett.percentInitialFill)
                {
                    Grid.QueueFillCell((uint) pair.Item1, (uint) pair.Item2);
                }
            }
            // });
            Grid.RunQueue();
        }

        void Update()
        {
            if (sett.resetFlag)
            {
                sett.Reset();
            }
            if (sett.restartFlag)
            {
                Restart();
                sett.restartFlag = false;
            }
            if (sett.playing && sett.intialFlag)
            {
                Restart();
                sett.intialFlag = false;
            }
            if (sett.playing)
            {
                timer -= Time.deltaTime;
                if (timer < 0)
                {
                    timer += 1f / sett.fps;
                    UpdateAllCells();
                    UpdateAnts();
                    Decay();
                    CurrentGrid = CurrentGrid == WRITE_GRID.GRID ? WRITE_GRID.BUFFER : WRITE_GRID.GRID;
                    frame++;
                    sett.decayRate *= 1f-sett.entropy;
                    sett.antChanceOfEarlyStop *= 1f + sett.entropy;
                    AntChanceOfEarlyStop *= 1f + sett.entropy;
                    if (sett.decayRate < .0001)
                    {
                        sett.decayRate = 0f;
                    }
                    if (sett.antChanceOfEarlyStop >= 1)
                    {
                        Ants.Clear();
                    }
                    CancelRuleChance += sett.entropy;
                }
            } 
            Draw();
        }

        void Draw()
        {
            BitField.BitField drawGrid = CurrentGrid == WRITE_GRID.GRID ? BufferGrid : Grid;

            foreach (var (x, y) in IterateRange(1, 1, (int) sett.Width+1, (int) sett.Height+1))
            {
                if (drawGrid.GetCell((uint) x, (uint) y) == 1)
                {
                    cellMap.SetTile(new Vector3Int(x, y, 0), black);
                }
                else
                {
                    cellMap.SetTile(new Vector3Int(x, y, 0), white);
                }
            }

            foreach (Ant ant in Ants)
            {
                cellMap.SetTile(new Vector3Int((int) ant.Location.x, (int) ant.Location.y, 0), red);
            }
        }
        void UpdateAllCells()
        {
            BitField.BitField writeGrid = CurrentGrid == WRITE_GRID.BUFFER ? BufferGrid : Grid; 
            BitField.BitField otherGrid = CurrentGrid == WRITE_GRID.GRID ? BufferGrid : Grid; 
            writeGrid.Clear();
            // Parallel.ForEach(IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1), pair =>
            foreach (var pair in IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1))
            {
                float rand = random.Next((frame+pair.ToString()+sett.seed), 0, 10_000) / 10_000f;
                
                if (rand < CancelRuleChance)
                {
                    if (otherGrid.GetCell((uint) pair.Item1, (uint) pair.Item2) == 1u)
                    {
                        writeGrid.QueueFillCell((uint) pair.Item1, (uint) pair.Item2);
                    }
                    else
                    {
                        writeGrid.QueueEmptyCell((uint) pair.Item1, (uint) pair.Item2);
                    }
                }
                else if (CheckRulesOnCell(pair.Item1, pair.Item2))
                {
                    writeGrid.QueueFillCell((uint) pair.Item1, (uint) pair.Item2);
                }
                else
                {
                    writeGrid.QueueEmptyCell((uint) pair.Item1, (uint) pair.Item2);
                }
            }
            // });
            writeGrid.RunQueue();
            if (CurrentGrid == WRITE_GRID.BUFFER)
            {
                BufferGrid = writeGrid;
            }
            else
            {
                Grid = writeGrid;
            }
        }

        void UpdateAnts()
        {
            BitField.BitField writeGrid = CurrentGrid == WRITE_GRID.BUFFER ? BufferGrid : Grid; 
            foreach (Ant ant in Ants)
            {
                var (path, walls) = ant.Step(ref writeGrid);
                foreach (Vector2 wall in walls)
                {
                    writeGrid.SetCell((uint) wall.x, (uint) wall.y, 1u);
                }
                foreach (Vector2 pathSeg in path)
                {
                    Pheremones.SetCell((uint) pathSeg.x, (uint) pathSeg.y, 1u);
                    writeGrid.SetCell((uint) pathSeg.x, (uint) pathSeg.y, 0u);
                }
            }
            if (CurrentGrid == WRITE_GRID.BUFFER)
            {
                BufferGrid = writeGrid;
            }
            else
            {
                Grid = writeGrid;
            }
        }

        void Decay()
        {
            BitField.BitField writeGrid = CurrentGrid == WRITE_GRID.BUFFER ? BufferGrid : Grid; 
            // Parallel.ForEach(IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1), pair =>
            foreach (var pair in IterateRange(1, 1, (int) sett.Width + 1, (int) sett.Height + 1))
            {
                float rand = random.Next((frame+pair.ToString()+sett.seed), 0, 10_000) / 10_000f;
                
                if (rand < sett.decayRate)
                {
                    Pheremones.QueueEmptyCell((uint) pair.Item1, (uint) pair.Item2);
                    writeGrid.QueueEmptyCell((uint) pair.Item1, (uint) pair.Item2);
                }
            }
            // });
            Pheremones.RunQueue();
            writeGrid.RunQueue();
            if (CurrentGrid == WRITE_GRID.BUFFER)
            {
                BufferGrid = writeGrid;
            }
            else
            {
                Grid = writeGrid;
            }
        }

        bool CheckRulesOnCell(int x, int y)
        {
            bool state = false;
            foreach (Rule rule in Rules)
            {
                state |= rule.Check(x, y);
            }
            return state;
        }

        public static bool ConwaysRuleLive(BitField.BitField grid, int x, int y)
        {
            uint liveNeighbors = grid.GetAllSetCellNeighbors((uint) x, (uint) y);
            uint cellState = grid.GetCell((uint) x, (uint) y);
            if (cellState == 1 && (liveNeighbors == 3 || liveNeighbors == 4))
            {
                return true;
            }
            return false;
        }

        public static bool ConwaysRuleDead(BitField.BitField grid, int x, int y)
        {
            uint liveNeighbors = grid.GetAllSetCellNeighbors((uint) x, (uint) y);
            uint cellState = grid.GetCell((uint) x, (uint) y);
            if (cellState == 0 && liveNeighbors == 3)
            {
                return true;
            }
            return false;
        }

        public static bool PheremoneRule(BitField.BitField grid, int x, int y)
        {
            uint pheremoneNeighbors = Pheremones.GetAllSetCartesianNeighbors((uint) x, (uint) y);
            uint cellState = grid.GetCell((uint) x, (uint) y);
            if (cellState == 1u && pheremoneNeighbors >= 3)
            {
                return true;
            }
            return false;
        }

        public class Rule
        {
            public delegate bool RuleFunc (BitField.BitField grid, int x, int y);
            private RuleFunc InternalRule;
            public Rule(RuleFunc ruleInternal)
            {
                InternalRule = ruleInternal;
            }

            public bool Check(int x, int y)
            {
                BitField.BitField readGrid = CurrentGrid == WRITE_GRID.GRID ? BufferGrid : Grid; 
                return InternalRule(readGrid, x, y);
            }
        }

        public class Ant
        {
            public Vector2 Location;
            private HashSet<Vector2> History = new();
            private CellularAutomataSettings Sett;
            private List<Vector2> Cardinals = new List<Vector2>{Vector2.down, Vector2.right, Vector2.up, Vector2.left};
            public enum ALLOWED_TURNS
            {
                RIGHT,
                LEFT,
                ALL,
                ALWAYS_TURN
            }

            public bool ForceTurn;
            private ALLOWED_TURNS TurnMode = ALLOWED_TURNS.ALL;
            private Vector2 LastTurn = Vector2.zero;
            public Ant(Vector2 startingLocation, CellularAutomataSettings sett, ALLOWED_TURNS turnType = ALLOWED_TURNS.ALL,
                    bool forceTurn = false)
            {
                Location = startingLocation;
                Sett = sett;
                ForceTurn = forceTurn;
                TurnMode = turnType;
                LastTurn = Cardinals[random.Next("ant1"+startingLocation, 0, 4)];
            }

            public (HashSet<Vector2>, HashSet<Vector2>) Step(ref BitField.BitField grid)
            {
                HashSet<Vector2> pathSides = new();
                HashSet<Vector2> path = new();
                Vector2 chosenDirection = ChooseDirection(ref grid);
                int pathLength = 1;
                Vector2 offsetDirection = new Vector2(chosenDirection.y, chosenDirection.x);
                int tunnelCount = Sett.tunnelNumber;
                if (InBounds(ref grid, Location + chosenDirection))
                {
                    Location += chosenDirection;
                    while (InBounds(ref grid, Location)
                        && (grid.GetCell((uint) Location.x, (uint) Location.y) != 1 || tunnelCount > 0)
                        && !Ants.Any(a=>a.Location == Location && a != this))
                    {
                        if (grid.GetCell((uint) Location.x, (uint) Location.y) == 1)
                        {
                            tunnelCount--;
                        }
                        if (InBounds(ref grid, Location + offsetDirection) && TurnMode != ALLOWED_TURNS.LEFT)
                        {
                            pathSides.Add(Location + offsetDirection);
                        }
                        if (InBounds(ref grid, Location - offsetDirection) && TurnMode != ALLOWED_TURNS.RIGHT)
                        {
                            pathSides.Add(Location - offsetDirection);
                        }
                        
                        path.Add(Location);
                        pathLength++;
                        Location += chosenDirection;
                        float rand = random.Next(frame+Location.ToString(), 0, 10_000) / 10_000f;
                        if (rand < AntChanceOfEarlyStop)
                        {
                            break;
                        }
                        
                    }
                    path.Remove(Location);
                    pathSides.Remove(Location + offsetDirection);
                    pathSides.Remove(Location - offsetDirection);
                    Location -= chosenDirection;
                    History.UnionWith(pathSides);
                }
                
                return (path, pathSides);
            }

            private bool InBounds(ref BitField.BitField grid, Vector2 vec)
            {
                return vec.x > 0 && vec.y > 0 && vec.x < grid.ColSize && vec.y < grid.RowSize;
            }

            private Vector2 ChooseDirection(ref BitField.BitField grid)
            {
                List<float> weights = new();
                List<Vector2> directionalOptions = new(Cardinals);
                if (TurnMode == ALLOWED_TURNS.LEFT)
                {
                    if (ForceTurn)
                    {
                        directionalOptions = new List<Vector2>(){Turn(LastTurn, true)};
                    }
                    else
                    {
                        directionalOptions.Remove(Turn(LastTurn, false));
                    }
                    
                }
                else if (TurnMode == ALLOWED_TURNS.RIGHT)
                {
                    if (ForceTurn)
                    {
                        directionalOptions = new List<Vector2>(){Turn(LastTurn, false)};
                    }
                    else
                    {
                        directionalOptions.Remove(Turn(LastTurn, true));
                    }
                }
                else if (TurnMode == ALLOWED_TURNS.ALWAYS_TURN)
                {
                    directionalOptions.Remove(LastTurn);
                    directionalOptions.Remove(LastTurn*-1f);
                }
                foreach (Vector2 dir in directionalOptions)
                {
                    weights.Add(WeightPath(ref grid, Location, dir));
                }
                float maxWeight = weights.Max();
                int maxCount = weights.Count(w=>w == maxWeight);
                int weightIndex = random.Next("ant2"+Location+weights[0]+History, 0, maxCount);
                int index = 0;
                int totalIndex = 0;
                foreach(var item in weights)
                {
                    if (item == maxWeight)
                    {
                        if (index == weightIndex)
                        {
                            LastTurn = directionalOptions[totalIndex];
                            break;
                        }
                        index++;
                    }
                    totalIndex++;
                }
                return LastTurn;
            }

            Vector2 Turn(Vector2 original, bool left)
            {
                if (left)
                {
                    return Cardinals[(Cardinals.IndexOf(original) + 1) % 4];
                }
                else
                {
                    return Cardinals[(Cardinals.IndexOf(original) + 3) % 4];
                }
            }

            // If negative if its an invalid path
            private float WeightPath(ref BitField.BitField grid, Vector2 start, Vector2 direction)
            {
                int pathLength = GetPathLength(ref grid, start, direction);
                float pathWeight = pathLength * Sett.antPathLengthWeight;
                pathWeight -= pathLength == 1 ? 1_000_000 : 0;
                float adjacencyWeight = GetAdjacentVisitCount(ref grid, start, direction) * Sett.antAdjacentVisitWeight;
                float weight = pathWeight - adjacencyWeight;
                if (GetIntersectingVisitCount(ref grid, start, direction) > 4)
                {
                    weight -= 1_000_000;
                }
                if (Ants.Any(a=>a.Location == start + direction))
                {
                    weight -= 1_000_000;
                }
                return weight;
            }

            private int GetPathLength(ref BitField.BitField grid, Vector2 start, Vector2 direction)
            {
                int pathLength = 1;
                Vector2 nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                int tunnelCount = Sett.tunnelNumber;
                while (InBounds(ref grid, nextCell) && (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) != 1 || tunnelCount > 0))
                {
                    if (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) == 1)
                    {
                        tunnelCount--;
                    }
                    pathLength++;
                    nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                }
                return pathLength;
            }

            private int GetAdjacentVisitCount(ref BitField.BitField grid, Vector2 start, Vector2 direction)
            {
                int pathLength = 1;
                int adjacentCount = 0;
                Vector2 offsetDirection = new Vector2(direction.y, direction.x);
                Vector2 nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                int tunnelCount = Sett.tunnelNumber;
                while (InBounds(ref grid, nextCell) && (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) != 1 || tunnelCount > 0))
                {
                    if (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) == 1)
                    {
                        tunnelCount--;
                    }
                    if (History.Contains(start + (pathLength * direction) + offsetDirection))
                    {
                        adjacentCount++;
                    }
                    if (History.Contains(start + (pathLength * direction) - offsetDirection))
                    {
                        adjacentCount++;
                    }
                    pathLength++;
                    nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                }
                return adjacentCount;
            }

            private int GetIntersectingVisitCount(ref BitField.BitField grid, Vector2 start, Vector2 direction)
            {
                int pathLength = 1;
                int intersectingCount = 0;
                Vector2 nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                int tunnelCount = Sett.tunnelNumber;
                while (InBounds(ref grid, nextCell) && (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) != 1 || tunnelCount > 0))
                {
                    if (grid.GetCell((uint) nextCell.x, (uint) nextCell.y) == 1)
                    {
                        tunnelCount--;
                    }
                    if (History.Contains(start + (pathLength * direction)))
                    {
                        intersectingCount++;
                    }
                    pathLength++;
                    nextCell = new((start + (pathLength * direction)).x, (start + (pathLength * direction)).y);
                }
                return intersectingCount;
            }



        }
    }
}
