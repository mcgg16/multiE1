using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
// Adding extras to proccess data 
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

public class AsyncServer : MonoBehaviour
{
    System.Threading.Thread SocketThread;
    volatile bool keepReading = false;

    public Robot robot; // To def that it has to move the cube
    public Dirty dirty; // To def the dirty spot
    public Floor floor;

    const string end = "<$>"; // Delimeter indicator
    const string cmd_delim = "<*>"; // To separate between commands idk might help parsing?

    readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();

    // Starts project
    void Start()
    {
        Application.runInBackground = true;
        startServer();
    }

    // Opens the server
    void startServer()
    {
        SocketThread = new System.Threading.Thread(networkCode);
        SocketThread.IsBackground = true;
        SocketThread.Start();
    }

    // Ensure acts on unity thread
    void Update()
    {
        while (mainThreadActions.TryDequeue(out var action))
        {
            try { action?.Invoke(); } catch (Exception ex) { Debug.LogError(ex); }
        }
    }

    private string getIPAddress()
    {
        IPHostEntry host;
        string localIP = "";
        host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (IPAddress ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                localIP = ip.ToString();
            }

        }
        return localIP;
    }

    // ADDED to add the delay
    [SerializeField] float moveDelaySeconds = 0.25f;

    // To keep the commands in order
    struct QueuedCmd
    {
        public System.Action run;
        public float delayAfter; // Num secs to wait after running this cmd
    }

    readonly Queue<QueuedCmd> playQueue = new Queue<QueuedCmd>();
    bool playing = false;

    // Check if should play or not
    void EnqueueCmd(System.Action act, float delayAfter = 0f)
    {
        playQueue.Enqueue(new QueuedCmd { run = act, delayAfter = delayAfter });
        if (!playing) StartCoroutine(PlayQueue());
    }

    // Start playing whatever is next
    System.Collections.IEnumerator PlayQueue()
    {
        playing = true;
        while (playQueue.Count > 0)
        {
            var cmd = playQueue.Dequeue();
            try { cmd.run?.Invoke(); } catch (System.Exception ex) { Debug.LogError(ex); }
            if (cmd.delayAfter > 0f) yield return new WaitForSeconds(cmd.delayAfter);
            else yield return null; // yield one frame for non-delayed cmds
        }
        playing = false;
    }



    Socket listener;
    Socket handler;

    void networkCode()
    {
        string data;

        // Data buffer for incoming data.
        byte[] bytes = new Byte[1024];

        // host running the application.
        //Create EndPoint
        IPAddress IPAdr = IPAddress.Parse("127.0.0.1"); // Dirección IP
        IPEndPoint localEndPoint = new IPEndPoint(IPAdr, 1108); // New port

        // Create a TCP/IP socket.
        listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Bind the socket to the local endpoint and 
        // listen for incoming connections.

        try
        {
            listener.Bind(localEndPoint);
            listener.Listen(10);

            // Start listening for connections.
            while (true)
            {
                keepReading = true;

                // Program is suspended while waiting for an incoming connection.
                Debug.Log("Waiting for Connection");     //It works

                handler = listener.Accept();
                Debug.Log("Client Connected");     //It doesn't work
                data = null;

                byte[] SendBytes = System.Text.Encoding.Default.GetBytes("You are connected to the server");
                handler.Send(SendBytes); // dar al cliente


                data = ""; // Makes sure it's not null bcs initiated above

                // An incoming connection needs to be processed.
                while (keepReading)
                {
                    bytes = new byte[4096]; // Changed buffer size from 1024 -> 4096
                    int bytesRec = handler.Receive(bytes);

                    if (bytesRec <= 0)
                    {
                        keepReading = false;
                        handler.Disconnect(true);
                        break;
                    }

                    // Accumulates all of the messages sent into same string
                    data += System.Text.Encoding.ASCII.GetString(bytes, 0, bytesRec);
                    Debug.Log("Server recieved client data: " + data);

                    // Extract the complete commands
                    while (true)
                    {
                        int iCmd = data.IndexOf(cmd_delim, StringComparison.Ordinal); // Some helper funct to find where there is a command separation rm ordinal maybe?
                        int iEnd = data.IndexOf(end, StringComparison.Ordinal);

                        int cut = -1;
                        bool ended = false;

                        // Found a full command between the indexes 
                        if (iCmd >= 0 && (iEnd < 0 || iCmd < iEnd))
                            cut = iCmd;
                        // The message has ended
                        else if (iEnd >= 0)
                        {
                            cut = iEnd; ended = true;
                        }
                        // Has not found a complete token yet
                        else
                            break;

                        // One command is everything before token
                        string cmd = data.Substring(0, cut).Trim(); // Extracts the command identified before the the token

                        // Removed the delimeter
                        data = data.Substring(cut + (ended ? end.Length : cmd_delim.Length));

                        // Now to check which command it should call based on what was extracted
                        if (!string.IsNullOrEmpty(cmd))
                        {
                            try
                            {
                                // setup_grid
                                if (cmd.StartsWith("setup_grid:", StringComparison.OrdinalIgnoreCase))
                                {
                                    var body = cmd.Split(':')[1];
                                    var parts = body.Split(',');
                                    int m = int.Parse(parts[0], CultureInfo.InvariantCulture);
                                    int n = int.Parse(parts[1], CultureInfo.InvariantCulture);

                                    // Ok so this is a concurrentQueue, where action is a funct w no params nor return val, and enqueue adds that funct to the queue so that in the update it can make sure the threads don't clash w each other

                                    mainThreadActions.Enqueue(() =>
                                    {
                                        Debug.Log($"Server extracted s_g {cmd}");
                                        EnqueueCmd(() => { if (floor) floor.SetupGrid(m, n); }, 0f);
                                        // Optional: place robot at (0,0) right after grid is ready
                                        // EnqueueCmd(() => { if (robot) robot.TeleportToGrid(0, 0); }, 0f);
                                    });
                                }

                                // Creates dirty tile 
                                else if (cmd.StartsWith("spawn_dirty:", StringComparison.OrdinalIgnoreCase))
                                {
                                    var body = cmd.Split(':')[1];
                                    var parts = body.Split(','); // Separating char is the ,
                                    int i = int.Parse(parts[0], CultureInfo.InvariantCulture); // Extracts the x row
                                    int j = int.Parse(parts[1], CultureInfo.InvariantCulture); // And the column not y cause unity is weird like that

                                    mainThreadActions.Enqueue(() =>
                                    {
                                        Debug.Log($"Server extracted s_d {cmd}");
                                        EnqueueCmd(() => { if (dirty) dirty.SetDirt(i, j); }, 0f);  // no delay after spawn
                                    });
                                }

                                // Moves robot to next point (i, j) and waits after exec 
                                else if (cmd.StartsWith("move_robot:", StringComparison.OrdinalIgnoreCase))
                                {
                                    var body = cmd.Split(':')[1];
                                    var parts = body.Split(',');
                                    int i = int.Parse(parts[0], CultureInfo.InvariantCulture);
                                    int j = int.Parse(parts[1], CultureInfo.InvariantCulture);

                                    mainThreadActions.Enqueue(() =>
                                    {
                                        Debug.Log($"Server extracted m_r move_robot: {i}, {j}");
                                        EnqueueCmd(() => { if (robot) robot.MoveTo(i, j); }, moveDelaySeconds);
                                    });
                                }

                                // Tells the dirt to die
                                else if (cmd.StartsWith("destroy_dirt", StringComparison.OrdinalIgnoreCase))
                                {
                                    mainThreadActions.Enqueue(() =>
                                    {
                                        Debug.Log("Server extracted d_d destroy_dirt");
                                        EnqueueCmd(() => { if (dirty) dirty.DestroyDirt(); }, 0f);
                                    });
                                }
                                // Edge case doesn't know what is going on
                                else
                                {
                                    mainThreadActions.Enqueue(() => Debug.LogWarning($"Server doesn't understand :( {cmd}"));
                                }
                            }
                            catch (Exception ex)
                            {
                                mainThreadActions.Enqueue(() => Debug.LogError($"Server error {ex} | cmd='{cmd}'"));
                            }
                        }

                    }


                    if (data.IndexOf("<$>") > -1)
                    {
                        break;
                    }

                    System.Threading.Thread.Sleep(1);
                }

                System.Threading.Thread.Sleep(1);
            }
        }
        catch (Exception e)
        {
            Debug.Log(e.ToString());
        }
    }


    void stopServer()
    {
        keepReading = false;

        //stop thread
        if (SocketThread != null)
        {
            SocketThread.Abort();
        }

        if (handler != null && handler.Connected)
        {
            handler.Disconnect(false);
            Debug.Log("Disconnected!");
        }
    }

    void OnDisable()
    {
        stopServer();
    }
}
