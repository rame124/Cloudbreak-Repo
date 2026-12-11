using UnityEngine;
using System.Collections.Generic;

public static class GPlanner
{

    private class Node
    {

        public Node parent;
        public float runningCost;
        public Dictionary<string, object> state;
        public GAction action;

        public Node(Node parent, float cost, Dictionary<string, object> state, GAction action)
        {
            this.parent = parent;
            this.runningCost = cost;
            this.state = state;
            this.action = action;
        }

    }

    public static Queue<GAction> Plan(HashSet<GAction> actions, Dictionary<string, object> worldState,
        Dictionary<string, object> goalState)
    {
        // build a list of actions
        List<GAction> usableActions = new List<GAction>();
        foreach (GAction act in actions)
        {
            act.DoReset();
            if (act.IsAchievable(null))
                usableActions.Add(act);
        }
        
        // start the graph with a dummy node
        List<Node> leaves = new List<Node>();
        Node start = new Node(null, 0, new Dictionary<string, object>(worldState), null);
        
        // build the graph
        bool success = BuildGraph(start, leaves, usableActions, goalState);
        if (!success)
        {
            //Debug.Log("No Plan Found");
            return null;
        }
        
        // find the lowest cost leaf
        Node cheapest = leaves[0];

        foreach (Node leaf in leaves)
        {
            if (leaf.runningCost < cheapest.runningCost)
                cheapest = leaf;
        }
        
        // extract the action sequence
        List<GAction> sequence = new List<GAction>();
        Node _node = cheapest;
        while (_node != null && _node.action != null)
        {
            sequence.Insert(0, _node.action);
            _node = _node.parent;
        }
        
        // turn action sequence into a queue and return said queue
        Queue<GAction> result = new Queue<GAction>();
        foreach (GAction act in sequence)
            result.Enqueue(act);

        return result;
    }

    private static bool BuildGraph(Node parent, List<Node> leaves, List<GAction> usableActions,
        Dictionary<string, object> goal)
    {

        bool foundOne = false;

        foreach (GAction action in usableActions)
        {
            // check to see if we can run the action right now
            if(!InState(action.Preconditions, parent.state))
                continue;

            // create a new state by applying its effects
            Dictionary<string, object> newState = PopulateState(parent.state, action.Effects);
            Node node = new Node(parent, parent.runningCost + action.cost, newState, action);

            // if this new state satisfies our goal, add it to leaves
            if (GoalAchieved(goal, newState))
            {
                
                leaves.Add(node);
                foundOne = true;

            }
            else
            {
                // otherwise keep building deeper, minus this action
                List<GAction> subset = ActionSubset(usableActions, action);
                if (BuildGraph(node, leaves, subset, goal))
                    foundOne = true;
            }
        }
        
        return foundOne;

    }

    private static bool GoalAchieved(Dictionary<string, object> goal, Dictionary<string, object> state)
    {

        // Each goal is a small state we want to see true
        foreach (KeyValuePair<string, object> _goal in goal)
            if (!state.ContainsKey(_goal.Key) || !state[_goal.Key].Equals(_goal.Value))
                return false;

        return true;

    }

    private static Dictionary<string, object> PopulateState(Dictionary<string, object> current,
        Dictionary<string, object> changes)
    {
        // copy the current state
        Dictionary<string, object> state = new Dictionary<string, object>(current);
        // apply each effect
        foreach (KeyValuePair<string, object> keyValuePair in changes)
            state[keyValuePair.Key] = keyValuePair.Value;
        
        return state;
    }

    private static bool InState(Dictionary<string, object> test, Dictionary<string, object> state)
    {
        foreach (KeyValuePair<string, object> keyValuePair in test)
            if (!state.ContainsKey(keyValuePair.Key) || !state[keyValuePair.Key].Equals(keyValuePair.Value))
                return false;

        return true;
    }

    private static List<GAction> ActionSubset(List<GAction> actions, GAction removeMe)
    {

        List<GAction> subset = new List<GAction>();

        foreach (GAction act in actions)
            if(!act.Equals(removeMe))
                subset.Add(act);

        return subset;

    }
    
}
