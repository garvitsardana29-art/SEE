
using System.Collections.Generic;
using SEE.Controls.KeyActions;
using SEE.Extensions;
using SEE.GraphElementRefs;
using SEE.Net.Actions.GraphElement;
using SEE.SceneManipulation;
using SEE.UserSettings;
using SEE.Utils;
using SEE.XR;
using Unity.Netcode;
using UnityEngine;

namespace SEE.Controls.ReversibleActions
{
    /// <summary>
    /// Toggles a sphere marker on a graph node.
    /// Supports undo, redo, and network synchronization.
    /// </summary>
    internal class MarkAction : AbstractPlayerAction
    {
        private string nodeID;
        private bool wasMarked;

        public override bool Update()
        {
            if (CurrentState == IReversibleAction.Progress.Completed)
            {
                return true;
            }

            GameObject target = null;

            if (UserSetting.IsDesktop
                && SEEInput.Select()
                && Raycasting.RaycastGraphElement(
                    out RaycastHit hit,
                    out GraphElementRef element,
                    requireInteractable: false) == HitGraphElement.Node
                && element.gameObject.TryGetComponent(
                    out InteractableObject interactable)
                && interactable.IsInteractable(hit.point))
            {
                target = element.gameObject;
            }
            else if (UserSetting.IsVR
                     && XRSEEActions.Selected
                     && InteractableObject.HoveredObjectWithWorldFlag != null
                     && InteractableObject.HoveredObjectWithWorldFlag
                         .gameObject.HasNodeRef())
            {
                XRSEEActions.Selected = false;
                target = InteractableObject.HoveredObjectWithWorldFlag.gameObject;
            }

            if (target == null)
            {
                return false;
            }

            ToggleMark(target);
            return true;
        }

        /// <summary>
        /// Saves the previous state and toggles the marker.
        /// </summary>
        private void ToggleMark(GameObject node)
        {
            nodeID = node.name;
            wasMarked = GameNodeMarker.IsMarked(node);

            SetMarked(node, !wasMarked);

            CurrentState = IReversibleAction.Progress.Completed;
        }

        /// <summary>
        /// Applies the marker state locally and informs other clients
        /// when a network session is active.
        /// </summary>
        private static void SetMarked(GameObject node, bool marked)
        {
            GameNodeMarker.SetMarked(node, marked);

            if (NetworkManager.Singleton != null
                && NetworkManager.Singleton.IsListening)
            {
                new MarkNetAction(node.name, marked).Execute();
            }
        }

        /// <summary>
        /// Restores the original marker state.
        /// </summary>
        public override void Undo()
        {
            base.Undo();

            GameObject node = GraphElementIDMap.Find(nodeID);

            if (node != null)
            {
                SetMarked(node, wasMarked);
            }
        }

        /// <summary>
        /// Reapplies the marker state.
        /// </summary>
        public override void Redo()
        {
            base.Redo();

            GameObject node = GraphElementIDMap.Find(nodeID);

            if (node != null)
            {
                SetMarked(node, !wasMarked);
            }
        }

        public static IReversibleAction CreateReversibleAction()
        {
            return new MarkAction();
        }

        public override IReversibleAction NewInstance()
        {
            return CreateReversibleAction();
        }

        public override ActionStateType GetActionStateType()
        {
            return ActionStateTypes.Mark;
        }

        public override HashSet<string> GetChangedObjects()
        {
            return nodeID == null
                ? new HashSet<string>()
                : new HashSet<string> { nodeID };
        }
    }
}
