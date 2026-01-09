using System;
using System.Collections.Generic;
using NavigationDJIA.World;
using QMind;
using QMind.Interfaces;
using UnityEngine;

namespace GrupoS
{
    public class QMindTester : IQMind
    {
        private WorldInfo _worldInfo;
        private QTableStorage _qStorage;
        private QTable _qTable;

        public void Initialize(WorldInfo worldInfo)
        {
            _worldInfo = worldInfo;
            _qStorage = new QTableStorage("TablaQ.csv");
            _qTable = new QTable(_qStorage);
        }

        public CellInfo GetNextStep(CellInfo currentPosition, CellInfo otherPosition)
        {
            // LOG SIMPLE
            Debug.Log(
                $"[TEST] Agent=({currentPosition.x},{currentPosition.y}) " +
                $"Zombie=({otherPosition.x},{otherPosition.y})"
            );

            string stateKey = BuildStateKey(currentPosition, otherPosition);

            List<QAction> validActions = GetValidActions(currentPosition);
            if (validActions.Count == 0)
                return currentPosition;

            QAction best = _qTable.GetBestAction(stateKey);
            QAction chosen = validActions.Contains(best) ? best : validActions[0];

            return ApplyAction(currentPosition, chosen);
        }

        private string BuildStateKey(CellInfo agent, CellInfo other)
        {
            //int dist = Math.Abs(agent.x - other.x) + Math.Abs(agent.y - other.y);
            var state = new QState(agent, other, _worldInfo); //, dist
            return state.ToKey();
        }

        //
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

                if (nx < 0 || ny < 0 ||
                    nx >= _worldInfo.WorldSize.x ||
                    ny >= _worldInfo.WorldSize.y)
                    continue;

                if (!_worldInfo[nx, ny].Walkable)
                    continue;

                actions.Add(action);
            }

            return actions;
        }

        private CellInfo ApplyAction(CellInfo agentCell, QAction action)
        {
            int nx = agentCell.x;
            int ny = agentCell.y;

            switch (action)
            {
                case QAction.Up:
                    return new CellInfo(agentCell.x, agentCell.y + 1);
                case QAction.Down:
                    return new CellInfo(agentCell.x, agentCell.y - 1);
                case QAction.Right:
                    return new CellInfo(agentCell.x + 1, agentCell.y);
                case QAction.Left:
                    return new CellInfo(agentCell.x - 1, agentCell.y);
                case QAction.Stay:
                default:
                    return agentCell;
            }

        }
        
    }

}