# Enemigo inteligente: patrullaje, seguimiento y detección visual

Tarea práctica de Unity. Autor: Jashir Israel Zambrano Cedeño, Ingeniería en Realidad Virtual y Videojuegos, UTM.

El enemigo sigue el ciclo **Patrulla → Detección → Persecución → Retorno → Patrulla**.

## Cómo abrirlo
1. Abre esta carpeta como proyecto en Unity Hub (versión **6000.6.9f1**, plantilla Universal 3D / URP).
2. Abre la escena `Assets/Scenes/EnemigoInteligente.unity`.
3. Pulsa **Play** y mueve al personaje (cápsula azul) con **WASD** o las flechas.

Si la escena no está, se puede regenerar con el menú **Tarea → Crear escena del enemigo**.

## Archivos principales
| Archivo | Qué hace |
|---|---|
| `Assets/Scripts/EnemyAI.cs` | Enemigo: `PingPong()`, `Follower()`, `Looking()` (producto punto), condición de abandono y estados. |
| `Assets/Scripts/PlayerMovement.cs` | Movimiento del personaje con teclado (Input System nuevo o clásico). |
| `Assets/Editor/EnemySceneBuilder.cs` | Menú de editor que arma la escena y asigna las referencias. |
| `Informe_Enemigo_Inteligente.pdf` | Informe con la explicación del código y la respuesta a la pregunta de diseño (Parte B). |

## Parámetros en el Inspector (Enemigo)
- `Speed`, `Chase Speed`: velocidad de patrulla y de persecución.
- `Min Distance`: distancia mínima al personaje.
- `View Angle`, `View Distance`: campo visual total y alcance.
- `Abandon Condition`: A (distancia al personaje), B (distancia al área de patrulla, por defecto) o C (distancia a la última posición de patrulla).
- `Abandon Distance`: la distancia X para abandonar.
- `Lose Sight Time`: condición combinada opcional (abandona si pierde de vista al personaje ese tiempo).
