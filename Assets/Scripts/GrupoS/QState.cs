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
        public int Dx { get; }
        public int Dy { get; }
        //
        public int DistBucket { get; }
        public int BorderType { get; }
        public int Mobility { get; }
        public int BlockMask { get; }
        public int DistTrend { get; }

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

            // - - Borde - -
            bool left = agent.x == 0;
            bool right = agent.x == world.WorldSize.x - 1;
            bool bottom = agent.y == 0;
            bool top = agent.y == world.WorldSize.y - 1;

            if ((left || right) && (bottom || top)) BorderType = 2;     // esquina
            else if (left || right || bottom || top) BorderType = 1;    // borde
            else BorderType = 0;                                        // interior

            // - - Bloqueos + movilidad - -
            int mobility = 0;
            int mask = 0;

            CheckDir(0, 1, 0);      // arriba,      bit0   
            CheckDir(0, -1, 1);     // abajo,       bit1
            CheckDir(-1, 0, 2);     // izquierda,   bit2
            CheckDir(1, 0, 3);      // derecha,     bit3

            void CheckDir(int dx, int dy, int bit)
            {
                int nx = agent.x + dx;
                int ny = agent.y + dy;

                if (nx < 0 || ny < 0 ||
                    nx >= world.WorldSize.x || ny >= world.WorldSize.y ||
                    !world[nx, ny].Walkable)
                {
                    mask |= (1 << bit);
                }

                else
                {
                    mobility++;
                }
            }

            // - - Bucket de movilidad - -
            Mobility =
                mobility <= 1 ? 0 :   // atrapado
                mobility == 2 ? 1 :   // pasillo
                2;                    // abierto

            BlockMask = mask;
        }

        public string ToKey()
        {
            return $"{Dx},{Dy}|{DistBucket}|{BorderType}|{Mobility}|{BlockMask}";
        }
    }
}