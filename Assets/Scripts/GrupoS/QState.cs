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

        // Entorno local en distancia 1
        // 4 bits: Up, Down, Left, Right (1 = libre, 0 = bloqueado)
        public int LocalMask { get; }

        // Tipo de zona local
        // 0 = abierto, 1 = pasillo, 2 = trampa
        public int ZoneType { get; }

        // Número de salidas que realmente alejan del enemigo
        // 0, 1 o 2+
        public int EscapeDirs { get; }

        public QState(CellInfo agent, CellInfo other, WorldInfo world)
        {
            // - - Posición relativa del enemigo - -
            Dx = Math.Clamp(other.x - agent.x, -5, 5);
            Dy = Math.Clamp(other.y - agent.y, -5, 5);

            // - - Entorno local (distancia 1) - - 
            int mask = 0;
            int freeCount = 0;
            int escapeCount = 0;

            // Direcciones
            CheckDir(0, 1, 0);   // Up
            CheckDir(0, -1, 1);  // Down
            CheckDir(-1, 0, 2);  // Left
            CheckDir(1, 0, 3);   // Right

            LocalMask = mask;

            // Zona
            ZoneType =
                freeCount <= 1 ? 2 :   // trampa
                freeCount == 2 ? 1 :   // pasillo
                0;                     // abierto

            EscapeDirs =
                escapeCount == 0 ? 0 :
                escapeCount == 1 ? 1 :
                2;

            // ---- funciones locales ----
            void CheckDir(int dx, int dy, int bit)
            {
                int nx = agent.x + dx;
                int ny = agent.y + dy;

                if (!IsFree(world, nx, ny))
                    return;

                mask |= (1 << bit);
                freeCount++;

                int distNow =
                    Math.Abs(agent.x - other.x) +
                    Math.Abs(agent.y - other.y);

                int distNext =
                    Math.Abs(nx - other.x) +
                    Math.Abs(ny - other.y);

                if (distNext > distNow)
                    escapeCount++;
            }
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
            return $"{Dx},{Dy}|{LocalMask}|{ZoneType}|{EscapeDirs}";
        }
    }
}