using UnityEngine;
using UnityEngine.Events;

public enum Symbol { Circle, Triangle, Square, Diamond }

public class WirePuzzle : MonoBehaviour
{
    [Header("Correct scheme")]
    [SerializeField]
    private Symbol[] socketForWire =
    {
        Symbol.Diamond,
        Symbol.Circle,
        Symbol.Triangle,
        Symbol.Square
    };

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
        if (solved) return false;

        if (wireConnected[wireIndex] || socketTaken[(int)socket])
            return false;

        if (socketForWire[wireIndex] != socket)
            return false;

        wireConnected[wireIndex] = true;
        socketTaken[(int)socket] = true;
        connectedCount++;

        if (connectedCount == socketForWire.Length)
            solved = true;
        return true;
    }

    public void DisconnectWire(int wireIndex)
    {
        if (!wireConnected[wireIndex]) return;

        Symbol socket = socketForWire[wireIndex];

        wireConnected[wireIndex] = false;
        socketTaken[(int)socket] = false;
        connectedCount--;

        if (solved)
            solved = false;
    }
}