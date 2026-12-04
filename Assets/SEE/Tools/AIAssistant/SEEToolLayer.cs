using System.Collections.Generic;
using System.Linq;
using SEE.Game;
using SEE.Game.City;
using SEE.Graphs;
using SEE.Utils;
using Sirenix.OdinInspector;
using UnityEngine;

namespace SEE.Tools.AIAssistant
{
    /// <summary>
    /// Step 0 of the KI prototype: a small set of "tools" that read SEE's graph
    /// and act on the 3D city. No AI is involved yet. Later, an LLM will call
    /// exactly these methods.
    /// </summary>
    public class SEEToolLayer : MonoBehaviour
    {
        /// <summary>
        /// Text to search for in node names. Typed into the Inspector for testing.
        /// </summary>
        [Tooltip("Text to search for in node names (case-insensitive).")]
        public string SearchText = "Login";

        /// <summary>
        /// Tool 1: returns all nodes in all loaded code cities whose
        /// SourceName contains <paramref name="text"/> (case-insensitive).
        /// </summary>
        public List<Node> FindNodes(string text)
        {
            List<Node> result = new();
            foreach (GameObject cityObject in GameObject.FindGameObjectsWithTag(Tags.CodeCity))
            {
                AbstractSEECity city = cityObject.GetComponent<AbstractSEECity>();
                Graph graph = city != null ? city.LoadedGraph : null;
                if (graph == null)
                {
                    continue; // This city has no graph loaded yet.
                }
                result.AddRange(graph.Nodes().Where(node =>
                    node.SourceName != null
                    && node.SourceName.ToLower().Contains(text.ToLower())));
            }
            return result;
        }
        
        [Button("Check graph connections")]
        private void CheckGraphConnections()
        {
            foreach (GameObject cityObject in
                     GameObject.FindGameObjectsWithTag(Tags.CodeCity))
            {
                AbstractSEECity city =
                    cityObject.GetComponent<AbstractSEECity>();

                if (city == null || city.LoadedGraph == null)
                    continue;

                var nodes = city.LoadedGraph.Nodes().ToList();

                int edgeCount = nodes.Sum(n => n.Outgoings.Count());

                int connectedNodes = nodes.Count(n =>
                    n.Outgoings.Any() || n.Incomings.Any());

                Node example = nodes.FirstOrDefault(n =>
                    n.Outgoings.Any() || n.Incomings.Any());

                Debug.Log(
                    $"[SEEToolLayer] Graph diagnosis:\n" +
                    $"Total nodes: {nodes.Count}\n" +
                    $"Total edges: {edgeCount}\n" +
                    $"Nodes with connections: {connectedNodes}\n" +
                    $"Example connected node: {example?.SourceName ?? "none"}"
                );
            }
        }

        /// <summary>
        /// Tool 3: highlights every given node that is visible in the city.
        /// Nodes without a GameObject (not drawn) are skipped instead of crashing.
        /// </summary>
        public int Highlight(IEnumerable<Node> nodes, float seconds = 10)
        {
            int count = 0;
            foreach (Node node in nodes)
            {
                if (node.HasGameObject())
                {
                    node.Operator().Highlight(seconds, showNotification: false);
                    count++;
                }
            }
            return count;
        }
        
                /// <summary>
        /// Tool 2a: the nodes that <paramref name="node"/> uses (its outgoing edges).
        /// </summary>
        public List<Node> GetDependencies(Node node)
        {
            return node.Outgoings.Select(edge => edge.Target).Distinct().ToList();
        }

        /// <summary>
        /// Tool 2b: the nodes that use <paramref name="node"/> (its incoming edges).
        /// </summary>
        public List<Node> GetDependents(Node node)
        {
            return node.Incomings.Select(edge => edge.Source).Distinct().ToList();
        }

        /// <summary>
        /// Tool 4a: the node that contains <paramref name="node"/> (e.g. the namespace
        /// of a class). Returns null if <paramref name="node"/> is a root.
        /// </summary>
        public Node GetParent(Node node)
        {
            return node.Parent;
        }

        /// <summary>
        /// Tool 4b: the nodes directly contained in <paramref name="node"/>
        /// (one level down, not grandchildren).
        /// </summary>
        public List<Node> GetChildren(Node node)
        {
            return node.Children().ToList();
        }

        /// <summary>
        /// Test button: shows where the node named <see cref="SearchText"/> is located
        /// (its chain of parents up to the root) and what it contains.
        /// </summary>
        [Button("Show location")]
        private void TestShowLocation()
        {
            Node node = PickOneNode(SearchText);
            if (node == null)
            {
                Debug.Log($"[SEEToolLayer] No node found for '{SearchText}'.\n");
                return;
            }

            // Walk up from the node to the root: Class -> Namespace -> ... -> root.
            List<string> path = new();
            for (Node current = GetParent(node); current != null; current = GetParent(current))
            {
                path.Add($"{current.SourceName} ({current.Type})");
            }

            List<Node> children = GetChildren(node);

            // Make the node, its parent (the surrounding district) and its children blink.
            List<Node> toHighlight = new() { node };
            if (GetParent(node) != null)
            {
                toHighlight.Add(GetParent(node));
            }
            toHighlight.AddRange(children);
            int highlighted = Highlight(toHighlight);

            Debug.Log($"[SEEToolLayer] {node.SourceName} (ID: {node.ID}, type: {node.Type})\n"
                      + $"  highlighted: {highlighted} of {toHighlight.Count} (node + parent + children)\n"
                      + $"  parent: {GetParent(node)?.SourceName ?? "none (root)"}\n"
                      + $"  path to root ({path.Count}): {string.Join(" -> ", path)}\n"
                      + $"  children ({children.Count}): "
                      + string.Join(", ", children.Take(20).Select(n => $"{n.SourceName} ({n.Type})"))
                      + (children.Count > 20 ? ", ..." : "") + "\n");
        }

        /// <summary>
        /// Picks one node for a search text: an exact name match if there is one,
        /// otherwise the first partial match. Returns null if nothing matches.
        /// </summary>
        private Node PickOneNode(string text)
        {
            List<Node> found = FindNodes(text);
            if (found.Count == 0)
            {
                return null;
            }
            Node exact = found.FirstOrDefault(n => n.SourceName.ToLower() == text.ToLower());
            return exact ?? found[0];
        }

        /// <summary>
        /// Test button: shows what the node named <see cref="SearchText"/> is connected to.
        /// </summary>
        [Button("Show dependencies")]
        private void TestShowDependencies()
        {
            Node node = PickOneNode(SearchText);
            if (node == null)
            {
                Debug.Log($"[SEEToolLayer] No node found for '{SearchText}'.\n");
                return;
            }

            List<Node> uses = GetDependencies(node);
            List<Node> usedBy = GetDependents(node);

           // Highlight(new[] { node }.Concat(uses).Concat(usedBy));

            Debug.Log($"[SEEToolLayer] {node.SourceName} (ID: {node.ID}, type: {node.Type})\n"
                      + $"  uses ({uses.Count}): {string.Join(", ", uses.Select(n => n.SourceName))}\n"
                      + $"  used by ({usedBy.Count}): {string.Join(", ", usedBy.Select(n => n.SourceName))}\n"
                      + $"  edge types: {string.Join(", ", node.Edges.Select(e => e.Type).Distinct())}\n"
                      + $"  children: {node.NumberOfChildren()}\n");
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }
        /// <summary>
        /// Test button shown in the Unity Inspector while the game runs.
        /// Searches for <see cref="SearchText"/> and highlights all hits.
        /// </summary>
        [Button("Find and highlight")]
        private void TestFindAndHighlight()
        {
            List<Node> found = FindNodes(SearchText);
            int highlighted = Highlight(found);
            Debug.Log($"[SEEToolLayer] '{SearchText}': {found.Count} nodes found, {highlighted} highlighted. "
                      + string.Join(", ", found.Take(10).Select(n => n.SourceName)) + "\n");
        }
    }
}
