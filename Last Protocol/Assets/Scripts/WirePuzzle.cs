using UnityEngine;
using UnityEngine.Events;

public enum Symbol { Circle, Triangle, Square, Diamond }

public class WirePuzzle : MonoBehaviour
{
    [Header("Correct scheme (as on the lid), top wire first")]
    [SerializeField]
    private Symbol[] socketForWire =
    {
        Symbol.Diamond,
        Symbol.Circle,
        Symbol.Triangle,
        Symbol.Square
    };

    [Header("Events")]
    public UnityEvent<int, Symbol> onCorrectConnection;
    public UnityEvent<int, Symbol> onWrongConnection;
    public UnityEvent onSolved;
    public UnityEvent onUnsolved; // Новое событие (опционально, если нужна реакция на разъединение)

    private bool[] wireConnected;
    private bool[] socketTaken;
    private int connectedCount;
    private bool solved;

    public bool IsSolved => solved;
    public int WireCount => socketForWire.Length;

    private void Awake()
    {
        wireConnected = new bool[socketForWire.Length];
        socketTaken = new bool[System.Enum.GetValues(typeof(Symbol)).Length];
    }

    public Symbol GetCorrectSocket(int wireIndex)
    {
        return socketForWire[wireIndex];
    }

    public bool TryConnect(int wireIndex, Symbol socket)
    {
        // Если уже решено, не даём ничего делать (или можно разрешить переподключение - см. ниже)
        if (solved) return false;

        // Если провод уже куда-то подключён (не должен быть, если мы корректно вызываем Disconnect)
        // или сокет занят - отказ
        if (wireConnected[wireIndex] || socketTaken[(int)socket])
            return false;

        if (socketForWire[wireIndex] != socket)
        {
            onWrongConnection?.Invoke(wireIndex, socket);
            return false;
        }

        wireConnected[wireIndex] = true;
        socketTaken[(int)socket] = true;
        connectedCount++;
        onCorrectConnection?.Invoke(wireIndex, socket);

        if (connectedCount == socketForWire.Length)
        {
            solved = true;
            onSolved?.Invoke();
        }
        return true;
    }

    // НОВЫЙ МЕТОД: Сбрасываем состояние провода
    public void DisconnectWire(int wireIndex)
    {
        if (!wireConnected[wireIndex]) return;

        // Находим, какой сокет был занят этим проводом
        Symbol socket = socketForWire[wireIndex];

        wireConnected[wireIndex] = false;
        socketTaken[(int)socket] = false;
        connectedCount--;

        // Если головоломка была решена, а мы разъединили - сбрасываем флаг
        if (solved)
        {
            solved = false;
            onUnsolved?.Invoke();
        }
    }
}