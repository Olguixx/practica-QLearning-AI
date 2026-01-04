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

        // Peligro global
        public int DistBucket { get; }

        // Tipo estructural local / 0 = abierto, 1 = pasillo, 2 = trampa
        public int ZoneType { get; }

        // Proyección de escape / 0 = muro inmediato, 1 = corto, 2 = largo
        public int EscapeForward { get; }

        // Zombie bloqueando la vía de escape / 0 = no, 1 = sí
        public int ZombieBlocking { get; }


        public QState(CellInfo agent, CellInfo other, WorldInfo world)
        {
            // - - Posición relativa del enemigo - -
            Dx = Math.Clamp(other.x - agent.x, -5, 5);
            Dy = Math.Clamp(other.y - agent.y, -5, 5);

            // - - Distancia categorizada - - 
            int dist = Math.Abs(other.x - agent.x) + Math.Abs(other.y - agent.y);

            DistBucket =
                dist <= 2 ? 0 :         // peligro inmediato
                dist <= 4 ? 1 :         // peligro moderado
                dist <= 6 ? 2 :         // seguro
                3;                      // muy seguro

            // --- Vecinos walkable ---
            bool up = IsFree(world, agent.x, agent.y + 1);
            bool down = IsFree(world, agent.x, agent.y - 1);
            bool left = IsFree(world, agent.x - 1, agent.y);
            bool right = IsFree(world, agent.x + 1, agent.y);

            int exits =
                (up ? 1 : 0) +
                (down ? 1 : 0) +
                (left ? 1 : 0) +
                (right ? 1 : 0);

            // --- Tipo de zona ---
            ZoneType =
                exits <= 1 ? 2 :        // trampa
                exits == 2 ? 1 :        // pasillo
                0;                      // abierto

            // --- Dirección de huida (alejándose del zombie) ---
            int fx = Math.Sign(agent.x - other.x);
            int fy = Math.Sign(agent.y - other.y);

            // --- Proyección de escape ---
            EscapeForward = ComputeEscape(world, agent.x, agent.y, fx, fy);

            // --- Zombie bloqueando la salida ---
            ZombieBlocking = IsZombieBlocking(agent, other, fx, fy) ? 1 : 0;
        }

        private static bool IsFree(WorldInfo world, int x, int y)
        {
            if (x < 0 || y < 0 ||
                x >= world.WorldSize.x ||
                y >= world.WorldSize.y)
                return false;

            return world[x, y].Walkable;
        }

        private static int ComputeEscape(WorldInfo world, int x, int y, int dx, int dy)
        {
            int free = 0;

            for (int i = 1; i <= 3; i++)
            {
                int nx = x + dx * i;
                int ny = y + dy * i;

                if (!IsFree(world, nx, ny))
                    break;

                free++;
            }

            return free == 0 ? 0 :
                   free <= 2 ? 1 :
                   2;
        }

        private static bool IsZombieBlocking(CellInfo agent, CellInfo zombie, int dx, int dy)
        {
            int zx = zombie.x - agent.x;
            int zy = zombie.y - agent.y;

            return Math.Sign(zx) == dx && Math.Sign(zy) == dy;
        }

        public string ToKey()
        {
            return $"{Dx},{Dy}|{DistBucket}|{ZoneType}|{EscapeForward}|{ZombieBlocking}";
        }
    }
}