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

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wireConnectSound;

    private int[] socketOfWire;   // -1 = не подключён
    private bool[] socketTaken;
    private int connectedCount;
    private bool solved;

    public bool IsSolved => solved;
    public int WireCount => socketForWire.Length;

    private void Awake()
    {
        socketOfWire = new int[socketForWire.Length];
        for (int i = 0; i < socketOfWire.Length; i++) socketOfWire[i] = -1;
        socketTaken = new bool[System.Enum.GetValues(typeof(Symbol)).Length];
    }

    public Symbol GetCorrectSocket(int wireIndex)
    {
        return socketForWire[wireIndex];
    }

    // Подключается к любому свободному гнезду (правильному или нет).
    public bool TryConnect(int wireIndex, Symbol socket)
    {
        if (solved) return false;
        if (socketOfWire[wireIndex] != -1 || socketTaken[(int)socket])
            return false;

        socketOfWire[wireIndex] = (int)socket;
        socketTaken[(int)socket] = true;
        connectedCount++;
        Play(wireConnectSound);
        if (connectedCount == socketForWire.Length)
            CheckResult();

        return true;
    }

    public void DisconnectWire(int wireIndex)
    {
        if (solved) return; // после победы провода заблокированы
        if (socketOfWire[wireIndex] == -1) return;

        socketTaken[socketOfWire[wireIndex]] = false;
        socketOfWire[wireIndex] = -1;
        connectedCount--;
    }

    private void CheckResult()
    {
        for (int i = 0; i < socketForWire.Length; i++)
        {
            if (socketOfWire[i] != (int)socketForWire[i])
            {
                return;
            }
        }

        solved = true;
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
    public void PlayWireConnectSound()
    {
        if (audioSource != null && wireConnectSound != null)
        {
            audioSource.PlayOneShot(wireConnectSound);
        }
    }
}