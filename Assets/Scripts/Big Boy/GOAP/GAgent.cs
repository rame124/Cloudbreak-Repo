using System;
using System.Collections.Generic;
using UnityEngine;

public class SubGoal
{

    public Dictionary<string, object> GoalStates;
    public bool RemoveOnComplete;

    public SubGoal(Dictionary<string, object> states, bool removeOnComplete)
    {
        GoalStates = states;
        RemoveOnComplete = removeOnComplete;
    }

}

[RequireComponent(typeof(IGoap))]
public class GAgent : MonoBehaviour
{

    private IGoap goapInterface;
    private HashSet<GAction> availableActions = new HashSet<GAction>();
    private Queue<GAction> currentActions;
    private SubGoal currentGoal;

    public Dictionary<SubGoal, int> goals = new Dictionary<SubGoal, int>();

    private void Start()
    {
        goapInterface = this.GetComponent<IGoap>();
        foreach (GAction action in this.GetComponents<GAction>())
            availableActions.Add(action);
    }

    public void RequestReplan()
    {

        if (currentActions == null || currentActions.Count == 0)
        {
            currentActions = null;
            return;
        }
        
        if (currentActions.Peek().canInterrupt)
            currentActions = null;
        
    }

    private void LateUpdate()
    {
        Dictionary<string, object> worldState = goapInterface.GetWorldState();

        SubGoal topReady = null;
        foreach (KeyValuePair<SubGoal, int> sg in SortGoalsByPriority())
        {

            if (GoalAchieved(sg.Key.GoalStates, worldState))
            {

                topReady = sg.Key;
                break;

            }

        }

        if (currentGoal != null && topReady != null && topReady != currentGoal)
        {
            GAction result;
            if (currentActions.TryPeek(out result) && result.canInterrupt)
            {
                GAction aborter = (currentActions?.Count > 0) ? currentActions.Peek() : null;
                goapInterface.PlanAborted(aborter, currentGoal);
                currentActions = null;
            }

        }

        if (currentActions != null && currentActions.Count > 0)
        {

            GAction action = currentActions.Peek();

            if (!action.Perform(gameObject))
                currentActions.Dequeue();

            return;

        }

        if (currentActions == null || currentActions.Count == 0)
        {

            if (currentActions != null && currentActions.Count == 0)
            {
                
                goapInterface.ActionsFinished(currentGoal);
                if (currentGoal.RemoveOnComplete)
                    goals.Remove(currentGoal);

            }

            currentActions = null;

            foreach (KeyValuePair<SubGoal, int> sg in SortGoalsByPriority())
            {

                Queue<GAction> plan = GPlanner.Plan(availableActions, worldState, sg.Key.GoalStates);

                if (plan != null)
                {
                    currentGoal = sg.Key;
                    currentActions = plan;
                    goapInterface.PlanFound(sg.Key, plan);
                    break;
                }
                else
                    goapInterface.PlanFailed(sg.Key);

            }
        }
    }

    private IEnumerable<KeyValuePair<SubGoal, int>> SortGoalsByPriority()
    {

        List<KeyValuePair<SubGoal, int>> list = new List<KeyValuePair<SubGoal, int>>(goals);
        list.Sort((a,b) => b.Value.CompareTo(a.Value));
        return list;

    }

    private bool GoalAchieved(Dictionary<string, object> goal, Dictionary<string, object> state)
    {

        foreach (KeyValuePair<string, object> kv in goal)
            if (!state.TryGetValue(kv.Key, out var val) || !val.Equals(kv.Value))
                return false;

        return true;

    }
}
