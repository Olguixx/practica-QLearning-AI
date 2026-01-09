using System;
using NavigationDJIA.World;

/// <summary>
/// TODO(alumno):
/// Define el "estado" que usará la Tabla Q para identificar cada situación del agente.
/// 
/// El estado debe contener toda la información necesaria para que el agente pueda
/// tomar decisiones informadas. Tú decides qué características incluir según lo
/// que consideres relevante para resolver el problema.
/// 
/// Ejemplos típicos de información que puede formar un estado:
///   - Posición del agente en la grid.
///   - Posición del otro personaje (enemigo).
///   - Distancia relativa entre agente y enemigo.
///   - Si hay muros en direcciones cercanas.
///   - Cualquier otro dato que consideres útil.
/// 
/// En este ejercicio te damos un ejemplo simple basado únicamente en las posiciones
/// del agente y del oponente. Puedes usarlo tal cual o ampliarlo.
/// 
/// IMPORTANTE: 
///  El estado debe poder convertirse a una clave única (string) mediante ToKey(),
///  ya que esa clave se usará como índice en la TablaQ y en el archivo CSV.
/// </summary>

namespace GrupoS
{
    public sealed class QState
    {
        // Dirección relativa del enemigo
        public int Dx { get; }
        public int Dy { get; }
        
        // Distancia global discretizada
        public int DistBucket { get; }

        // Tendencia de distancia respecto al paso anterior
        // 0 = se acerca, 1 = igual, 2 = se aleja
        public int DistTrend { get; }

        // Entorno local en distancia 1
        // 4 bits: Up, Down, Left, Right (1 = libre, 0 = bloqueado)
        public int LocalMask { get; }

        public QState(CellInfo agent, CellInfo other, WorldInfo world, int prevDist)
        {
            // - - Posición relativa del enemigo - -
            Dx = Math.Clamp(other.x - agent.x, -5, 5);
            Dy = Math.Clamp(other.y - agent.y, -5, 5);

            // - - Distancia categorizada - - 
            int dist = Math.Abs(other.x - agent.x) + Math.Abs(other.y - agent.y);

            DistBucket =
                dist <= 2 ? 0 :     // peligro inmediato
                dist <= 4 ? 1 :     // peligro moderado
                dist <= 6 ? 2 :     // seguro
                3;                  // MUY seguro

            // - - Tendencia de distancia respecto al paso anterior - -
            if (dist > prevDist) DistTrend = 2;
            else if (dist == prevDist) DistTrend = 1;
            else DistTrend = 0;

            // - - Entorno local (distancia 1) - - 
            int mask = 0;

            if (IsFree(world, agent.x, agent.y + 1)) mask |= 1 << 0;
            if (IsFree(world, agent.x, agent.y - 1)) mask |= 1 << 1;
            if (IsFree(world, agent.x - 1, agent.y)) mask |= 1 << 2;
            if (IsFree(world, agent.x + 1, agent.y)) mask |= 1 << 3;

            LocalMask = mask;
        }

        private static bool IsFree(WorldInfo world, int x, int y)
        {
            if (x < 0 || y < 0 ||
                x >= world.WorldSize.x ||
                y >= world.WorldSize.y)
                return false;

            return world[x, y].Walkable;
        }


        public string ToKey()
        {
            return $"{Dx},{Dy}|{DistBucket}|{DistTrend}|{LocalMask}";
        }
    }
}