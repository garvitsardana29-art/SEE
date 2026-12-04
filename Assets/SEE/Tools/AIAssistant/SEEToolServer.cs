using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SEE.Tools.AIAssistant
{
    /// <summary>
    /// Step A4.1 of the KI prototype: a tiny HTTP server inside SEE so that programs
    /// outside of Unity (later: our MCP server) can talk to SEE.
    ///
    /// For now it only answers <c>GET /ping</c> with <c>{"ok": true}</c>.
    /// It does not touch the graph or any Unity object yet, so no main-thread
    /// handling is needed in this step (that comes in A4.2).
    ///
    /// Security: the server listens on 127.0.0.1 only, so it can only be reached
    /// from this computer, not from the network.
    /// </summary>
    public class SEEToolServer : MonoBehaviour
    {
        /// <summary>
        /// The port to listen on. Not 5001/5005, which Sarah's chatbot and Rasa use.
        /// </summary>
        [Tooltip("Local port of the tool server (http://127.0.0.1:<port>/).")]
        public int Port = 8765;

        /// <summary>
        /// The HTTP listener. Null while the server is not running.
        /// </summary>
        private HttpListener listener;

        /// <summary>
        /// Starts the server when the game starts (Play mode).
        /// </summary>
        private void Start()
        {
            try
            {
                listener = new HttpListener();
                listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
                listener.Start();
                // Wait for requests on a background thread so that Unity does not freeze.
                Task.Run(ListenLoop);
                Debug.Log($"[SEEToolServer] Listening on http://127.0.0.1:{Port}/\n");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SEEToolServer] Could not start on port {Port}: {e.Message}\n");
                listener = null;
            }
        }

        /// <summary>
        /// Runs on a background thread: waits for one request after the other
        /// until the listener is stopped.
        /// </summary>
        private async Task ListenLoop()
        {
            while (listener != null && listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception)
                {
                    // The listener was stopped (game ended). Leave the loop quietly.
                    break;
                }
                HandleRequest(context);
            }
        }

        /// <summary>
        /// Answers one request. Background thread: must not touch the graph or GameObjects.
        /// </summary>
        private void HandleRequest(HttpListenerContext context)
        {
            string method = context.Request.HttpMethod;
            string path = context.Request.Url.AbsolutePath;
            Debug.Log($"[SEEToolServer] {method} {path}\n");

            if (method == "GET" && path == "/ping")
            {
                SendJson(context, 200, "{\"ok\": true}");
            }
            else
            {
                SendJson(context, 404, "{\"ok\": false, \"error\": \"unknown endpoint\"}");
            }
        }

        /// <summary>
        /// Sends <paramref name="json"/> with the given HTTP <paramref name="statusCode"/>
        /// and closes the response.
        /// </summary>
        private static void SendJson(HttpListenerContext context, int statusCode, string json)
        {
            try
            {
                byte[] body = Encoding.UTF8.GetBytes(json);
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.ContentLength64 = body.Length;
                context.Response.OutputStream.Write(body, 0, body.Length);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SEEToolServer] Could not send response: {e.Message}\n");
            }
            finally
            {
                context.Response.Close();
            }
        }

        /// <summary>
        /// Stops the server so the port is free again for the next Play.
        /// </summary>
        private void OnDestroy()
        {
            StopServer();
        }

        /// <summary>
        /// Also stop when the application quits (OnDestroy is not always called in time).
        /// </summary>
        private void OnApplicationQuit()
        {
            StopServer();
        }

        /// <summary>
        /// Stops and releases the listener. Safe to call more than once.
        /// </summary>
        private void StopServer()
        {
            if (listener == null)
            {
                return;
            }
            try
            {
                listener.Stop();
                listener.Close();
            }
            catch (Exception)
            {
                // Already stopped: nothing to do.
            }
            listener = null;
            Debug.Log("[SEEToolServer] Stopped.\n");
        }
    }
}
