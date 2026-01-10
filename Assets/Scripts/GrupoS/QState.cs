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
        // DIRECCIÓN RELATIVA DEL ENEMIGO
        // Indican dónde está el enemigo respecto al agente en coordenadas relativas, no absolutas.
        // Permite que el agente aprenda patrones de huida independientes del mapa, generalizando a distintos escenarios.
        public int Dx { get; }
        public int Dy { get; }
        
        // DISTANCIA GLOBAL DISCRETIZADA
        //
        public int DistBucket { get; }

        // ENTORNO LOCAL
        // Codifica si las cuatro casillas adyacentes son transitables -> 4 bits: Up, Down, Left, Right (1 = libre, 0 = bloqueado).
        // Evita movimientos imposibles; permitir distinguir pasillos, esquinas y zonas abiertas; hace que el agente 'vea' el laberinto localmente.
        public int LocalMask { get; }

        // TIPO DE ZONA LOCAL
        // Resume la estructura local del mapa en una sola variable -> 0 = abierto, 1 = pasillo, 2 = trampa.
        // Aprendizaje más rápido, menos estados y mejor generalización.
        public int ZoneType { get; }

        // DIRECCIONES DE ESCAPE REALES
        // Cuenta cuántas salidas disponibles aumentan la distancia al enemigo, no solo si están libres -> 0, 1 o 2+.
        // Evita falsas huidas: pasillos que parecen libres pero son trampa o movimientos que empeoran la situación. 
        public int EscapeDirs { get; }

        public QState(CellInfo agent, CellInfo other, WorldInfo world)
        {
            // - - Posición relativa del enemigo - -
            // Se limita el rango para evitar un excesivo crecimiento del espacio de estados.
            Dx = Math.Clamp(other.x - agent.x, -5, 5);
            Dy = Math.Clamp(other.y - agent.y, -5, 5);

            // - - Entorno local (distancia 1) - - 
            int mask = 0;
            int freeCount = 0;
            int escapeCount = 0;

            // - - Evaluación de las cuatro direcciones adyacentes - -
            // Se analiza el entorno inmediato, información siempre disponible y suficiente para la toma de decisiones de huida.
            CheckDir(0, 1, 0);   // Up
            CheckDir(0, -1, 1);  // Down
            CheckDir(-1, 0, 2);  // Left
            CheckDir(1, 0, 3);   // Right

            // Máscara final de entorno local
            LocalMask = mask;

            // - - Clasificación de la zona según su movilidad - -
            // Permite distinguir situaciones peligrosas sin depender del mapa global.
            ZoneType =
                freeCount <= 1 ? 2 :   // trampa
                freeCount == 2 ? 1 :   // pasillo
                0;                     // abierto

            // - - Número de direcciones que mejoran la huida - -
            EscapeDirs =
                escapeCount == 0 ? 0 :
                escapeCount == 1 ? 1 :
                2;

            // - - FUNCION LOCAL DE ANÁLISIS DE DIRECCIÓN - -
            void CheckDir(int dx, int dy, int bit)
            {
                int nx = agent.x + dx;
                int ny = agent.y + dy;

                // Descarta muros y salidas fuera del mapa.
                // Esto garantiza que nunca se aprendan movimientos imposibles.
                if (!IsFree(world, nx, ny))
                    return;

                // Marca la dirección como libre
                mask |= (1 << bit);
                freeCount++;

                int distNow =
                    Math.Abs(agent.x - other.x) +
                    Math.Abs(agent.y - other.y);

                int distNext =
                    Math.Abs(nx - other.x) +
                    Math.Abs(ny - other.y);

                // Detecta si moverse en esa dirección realmente mejora la huida.
                // Aquí el agente empieza a tomar decisiones estratégicas.
                if (distNext > distNow)
                    escapeCount++;
            }
        }

        private static bool IsFree(WorldInfo world, int x, int y)
        {
            // Control de límites del mapa y transitabilidad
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