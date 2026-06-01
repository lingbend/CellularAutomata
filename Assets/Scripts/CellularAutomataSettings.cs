using System;
using Unity.Properties;
using UnityEngine;

namespace CellularAutomata
{
    [CreateAssetMenu(fileName = "CellularAutomataSettings", menuName = "ScriptableObjects/CellularAutomataSettings", order = 1)]
    public class CellularAutomataSettings : ScriptableObject
    {
        internal enum WRITE_GRID
        {
            GRID,
            BUFFER
        }

        [CreateProperty]
        public uint Height = 100u;
        [CreateProperty]
        public uint Width = 100u;
        [CreateProperty]
        public int seed = 0;
        [CreateProperty]
        public float percentInitialFill = .5f;
        [CreateProperty]
        public float decayRate = 0f;
        [CreateProperty]
        public float baseDecayRate = 0f;
        [CreateProperty]
        public float entropy = 0f;
        [CreateProperty]
        public float antChanceOfEarlyStop = .01f;
        [CreateProperty]
        public int tunnelNumber = 0;
        [CreateProperty]
        public float antPathLengthWeight = .9f;
        [CreateProperty]
        public float antAdjacentVisitWeight = .1f;
        [CreateProperty]
        public float percentRightAnts = 0f;
        [CreateProperty]
        public bool forceRightAnts = true;
        [CreateProperty]
        public float percentLeftAnts = 0f;
        [CreateProperty]
        public bool forceLeftAnts = true;
        [CreateProperty]
        public float percentNormalAnts = 1f;
        [CreateProperty]
        public float percentOnlyTurnAnts = 0f;
        [CreateProperty]
        public float fps = 60.0f;
        [CreateProperty]
        public int numberOfAnts = 3;

        [CreateProperty]
        public bool resetFlag = false;
        [CreateProperty]
        public bool restartFlag = false;
        [CreateProperty]
        public bool playing = false;
        [CreateProperty]
        public bool intialFlag = true;
        [CreateProperty]
        public bool fillBorder = true;
        public void Reset()
        {
            fillBorder = true;
            Height = 100u;
            Width = 100u;
            seed = UnityEngine.Random.Range(1, 10_000);
            percentInitialFill = .5f;
            decayRate = baseDecayRate = 0f;
            entropy = 0f;
            antChanceOfEarlyStop = .01f;
            tunnelNumber = 0;
            antPathLengthWeight = .9f;
            antAdjacentVisitWeight = .1f;
            percentRightAnts = 0f;
            forceRightAnts = true;
            percentLeftAnts = 0f;
            forceLeftAnts = true;
            percentNormalAnts = 1f;
            percentOnlyTurnAnts = 0f;
            fps = 1.0f;
            numberOfAnts = 3;
            resetFlag = false;
            restartFlag = false;
        }
    }
}
