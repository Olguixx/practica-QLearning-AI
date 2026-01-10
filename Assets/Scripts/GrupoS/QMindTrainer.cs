using System;
using System.Collections.Generic;
using UnityEngine;
using NavigationDJIA.Interfaces;
using NavigationDJIA.World;
using QMind;
using QMind.Interfaces;

namespace GrupoS
{
    public class QMindTrainer : IQMindTrainer
    {
        private QMindTrainerParams _params;
        private WorldInfo _worldInfo;
        INavigationAlgorithm _navigationAlgorithm;

        private QTableStorage _qStorage;
        private QTable _qTable;

        private CellInfo _agentPosition;
        private CellInfo _otherPosition;
        //
        private CellInfo _previousAgentPosition;
        private bool _lastActionInvalid;

        private float _return;
        private float _returnAveraged;
        private static readonly System.Random _random = new System.Random();

        private int _previousDistance;

        #region IQMindTrainer implementation

        public CellInfo AgentPosition => _agentPosition;
        public CellInfo OtherPosition => _otherPosition;

        public int CurrentEpisode { get; private set; }
        public int CurrentStep { get; private set; }

        public float Return => _return;
        public float ReturnAveraged => _returnAveraged;

        public event EventHandler OnEpisodeStarted;
        public event EventHandler OnEpisodeFinished;


        #endregion

        public void Initialize(QMindTrainerParams qMindTrainerParams, WorldInfo worldInfo, INavigationAlgorithm navigationAlgorithm)
        {
            _params = qMindTrainerParams;
            _worldInfo = worldInfo;
            _navigationAlgorithm = navigationAlgorithm;
            _navigationAlgorithm.Initialize(worldInfo);

            _qStorage = new QTableStorage("TablaQ.csv");
            _qTable = new QTable(_qStorage);

            // PARÁMETROS ÓPTIMOS INICIALES
            _params.alpha = 0.2f;     // learning rate
            _params.gamma = 0.9f;     // importancia del futuro
            _params.epsilon = 0.8f;   // exploración inicial alta

            CurrentEpisode = 0;
            StartNewEpisode();
        }

        private void StartNewEpisode()
        {
            CurrentEpisode++;
            CurrentStep = 0;
            _return = 0f;
            _returnAveraged = 0f;

            _agentPosition = _worldInfo.RandomCell();
            _previousAgentPosition = _agentPosition;
            _otherPosition = _worldInfo.RandomCell();

            _previousAgentPosition = _agentPosition;
            _previousDistance = Math.Abs(_agentPosition.x - _otherPosition.x) + Math.Abs(_agentPosition.y - _otherPosition.y);

            // Decaimiento cada 50 ep
            if (CurrentEpisode % 50 == 0)
            {
                const float epsilonMin = 0.05f;
                const float epsilonDecay = 0.99f;
                _params.epsilon = Math.Max(epsilonMin, _params.epsilon * epsilonDecay);

                const float alphaMin = 0.05f;
                const float alphaDecay = 0.995f;
                _params.alpha = Math.Max(alphaMin, _params.alpha * alphaDecay);
            }

            OnEpisodeStarted?.Invoke(this, EventArgs.Empty);
        }

        private void EndEpisode()
        {
            _qTable.SaveToCsv();

            OnEpisodeFinished?.Invoke(this, EventArgs.Empty);

            Debug.Log(
                $"[EP END] Episode={CurrentEpisode} " +
                $"Steps={CurrentStep} " +
                $"ReturnAvg={_returnAveraged:F2}"
            );

            if (_params.episodes > 0 && CurrentEpisode >= _params.episodes)
            {
                return;
            }

            StartNewEpisode();
        }

        public void DoStep(bool train)
        {
            // Estado actual del agente
            string stateKey = BuildStateKey(_agentPosition, _otherPosition);

            // Seleciona la acción a realizar
            QAction action = ChooseAction(stateKey, train);

            // Nuevos estados del agente y del oponente
            CellInfo newAgentPos = ApplyAction(_agentPosition, action);
            CellInfo newOtherPos = MoveOpponent(_otherPosition, newAgentPos.Walkable ? newAgentPos : _agentPosition);
            
            // Nuevo estado del agente
            string nextStateKey = BuildStateKey(newAgentPos, newOtherPos);

            // Calcula la recompensa
            float reward = ComputeReward(newAgentPos, newOtherPos);

            /*
            // Debug
            Debug.Log(
                $"[TRAIN] Step={CurrentStep} " +
                $"Agent=({_agentPosition.x},{_agentPosition.y}) " +
                $"Zombie=({_otherPosition.x},{_otherPosition.y}) " +
                $"Reward={reward:F2} " +
                $"Invalid={_lastActionInvalid}"
            );*/

            if (train)
            {
                UpdateQ(stateKey, action, reward, nextStateKey);
            }

            // posiciones anteriores
            _previousAgentPosition = _agentPosition;
            _previousDistance =
                Math.Abs(_agentPosition.x - _otherPosition.x) +
                Math.Abs(_agentPosition.y - _otherPosition.y);

            // actualiza las posiciones
            _agentPosition = newAgentPos;
            _otherPosition = newOtherPos;

            // Actualizamos estadísticas de recompensas
            CurrentStep++;
            _return += reward;
            _returnAveraged = (_returnAveraged * (CurrentStep - 1) + reward) / CurrentStep;

            // Comprobación de si estamos en el fin de episodio
            if (IsTerminalState(_agentPosition, _otherPosition))
            {
                EndEpisode();
            }
        }

        #region Parte a implementar por el alumno

        private string BuildStateKey(CellInfo agent, CellInfo other)
        {
            var state = new QState(agent, other, _worldInfo); //, _previousDistance
            return state.ToKey();
        }

        /// <summary>
        /// Ejemplo orientativo:
        ///    - Si train == false, puedes usar la mejor acción.
        ///    - Si train == true, con probabilidad epsilon elegir acción aleatoria,
        ///      y con probabilidad 1-epsilon la mejor según _qTable.GetBestAction(stateKey).
        /// </summary>
        private QAction ChooseAction(string stateKey, bool train)
        {
            // El agente nunca considera acciones ilegales.
            // Evita aprender acciones inválidas.
            List<QAction> validActions = GetValidActions(_agentPosition);

            if (validActions.Count == 0)
                return QAction.Stay;

            // TODO (alumno):
            // 1. Si !train -> return _qTable.GetBestAction(stateKey);
            if (!train)
            {
                QAction best = _qTable.GetBestAction(stateKey);
                if (validActions.Contains(best))
                    return best;

                return validActions[_random.Next(validActions.Count)];
            }

            // 2. Si train:
            //    - double r = _random.NextDouble();
            double r = _random.NextDouble();
            //    - si r < _params.epsilon -> acción aleatoria
            if(r < _params.epsilon)
            {
                return validActions[_random.Next(validActions.Count)];
            }

            //
            QAction greedy = _qTable.GetBestAction(stateKey);
            if (validActions.Contains(greedy))
                return greedy;

            return validActions[_random.Next(validActions.Count)];

        }

        /// <summary>
        /// Actualización de Q-Learning:
        /// Q(s,a) = (1 - alpha) * Q(s,a) + alpha * (reward + gamma * max_a' Q(s',a')).
        /// Usa _qTable.GetQ, _qTable.SetQ y _qTable.GetMaxQ.
        /// </summary>
        private void UpdateQ(string stateKey, QAction action, float reward, string nextStateKey)
        {
            // TODO (alumno):
            // float oldQ = _qTable.GetQ(stateKey, action);
            float oldQ = _qTable.GetQ(stateKey, action);
            // float maxQNext = _qTable.GetMaxQ(nextStateKey);
            float maxQNext = _qTable.GetMaxQ(nextStateKey);
            // float target = reward + _params.gamma * maxQNext;
            float target = reward + _params.gamma * maxQNext;
            // float newQ = (1 - _params.alpha) * oldQ + _params.alpha * target;
            float newQ = (1 - _params.alpha) * oldQ + _params.alpha * target;
            // _qTable.SetQ(stateKey, action, newQ);
            _qTable.SetQ(stateKey, action, newQ);
        }

        /// <summary>
        /// Función de recompensa.
        /// Ejemplo orientativo:
        ///   si agent == other -> recompensa positiva grande (captura)
        ///   si no -> pequeña penalización negativa por cada paso.
        /// </summary>
        private float ComputeReward(CellInfo agent, CellInfo other)
        {
            // TODO (alumno).
            // Ejemplo orientativo:
            // if (agent == other) return 10f;
            // else return -0.01f;

            // A) MUERTE
            // Penalizacion fuerte para dejar el objetivo ppal claro -> SOBREVIVIR.
            if (agent == other)
                return -100f;

            // B) RECOMPENSA BASE POR PASO
            // Como el objectivo principal es sobrevivir, cada paso será una recompensa mínima.
            float reward = +0.05f; 

            // CÁLCULO DE MOVILIDAD LOCAL
            // Se evalúa cuántas salidas tiene el agente en su posición actual.
            int free = 0;
            if (_worldInfo[agent.x + 1, agent.y].Walkable) free++;
            if (_worldInfo[agent.x - 1, agent.y].Walkable) free++;
            if (_worldInfo[agent.x, agent.y + 1].Walkable) free++;
            if (_worldInfo[agent.x, agent.y - 1].Walkable) free++;

            // C) TIPO DE ZONA
            // Premia zonas abiertas y penaliza las situaciones de riesgo.
            if (free <= 1) reward -= 0.6f;       // trampa
            else if (free == 2) reward -= 0.2f;  // pasillo
            else reward += 0.2f;                 // abierto

            // D) PROGRESO REAL DE HUIDA
            // La distancia ya no define el estado, pero sí evalúa si la acción es mala o buena.
            int distNow =
                Math.Abs(agent.x - other.x) +
                Math.Abs(agent.y - other.y);

            int distPrev =
                Math.Abs(_previousAgentPosition.x - other.x) +
                Math.Abs(_previousAgentPosition.y - other.y);

            if (distNow > distPrev) reward += 0.4f;         // mejora la huida
            else if (distNow < distPrev) reward -= 0.4f;    // empeora la situación

            // E) PENALIZAR LA NO MOVILIDAD
            // Evita bucles y estancamiento en zonas aparentemente seguras.
            if (agent.x == _previousAgentPosition.x &&
                agent.y == _previousAgentPosition.y)
            {
                reward -= 0.3f;
            }

            return reward;
        }

        /// <summary>
        /// Condición de final de episodio.
        /// Lo más simple: cuando agente y oponente están en la misma celda.
        /// También puedes definir una probabilidad para el parámetro v visto en clase.
        /// </summary>
        private bool IsTerminalState(CellInfo agent, CellInfo other)
        {
            // TODO (alumno):
            // return agent == other;
            return agent == other || (_params.maxSteps > 0 && CurrentStep >= _params.maxSteps);
        }


        private CellInfo ApplyAction(CellInfo agentCell, QAction action)
        {
            int nx = agentCell.x;;
            int ny = agentCell.y;

            switch (action)
            {
                case QAction.Up:    ny += 1; break;
                case QAction.Down:  ny -= 1; break;
                case QAction.Right: nx += 1; break;
                case QAction.Left:  nx -= 1; break;
                case QAction.Stay:  return agentCell;
            }

            return _worldInfo[nx, ny];
        }


        private CellInfo MoveOpponent(CellInfo opponent, CellInfo target)
        {
            var path = _navigationAlgorithm.GetPath(opponent, target, 1);
            if (path.Length > 0)
                return path[0];

            return opponent;
        }
        #endregion

        private List<QAction> GetValidActions(CellInfo agent)
        {
            List<QAction> actions = new List<QAction>();

            foreach (QAction action in Enum.GetValues(typeof(QAction)))
            {
                int nx = agent.x;
                int ny = agent.y;

                switch (action)
                {
                    case QAction.Up:    ny += 1; break;
                    case QAction.Down:  ny -= 1; break;
                    case QAction.Right: nx += 1; break;
                    case QAction.Left:  nx -= 1; break;
                    case QAction.Stay:
                        actions.Add(QAction.Stay);
                        continue;
                }

                // fuera del mapa → NO válida
                if (nx < 0 || ny < 0 ||
                    nx >= _worldInfo.WorldSize.x || ny >= _worldInfo.WorldSize.y)
                    continue;

                // muro → NO válida
                if (!_worldInfo[nx, ny].Walkable)
                    continue;

                actions.Add(action);
            }

            return actions;
        }
    }
}
