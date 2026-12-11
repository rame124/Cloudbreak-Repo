using System.Collections.Generic;
using UnityEngine;

public interface IGoap
{

    Dictionary<string, object> GetWorldState();

    void PlanFailed(SubGoal failedGoal);
    void PlanFound(SubGoal goal, Queue<GAction> actions);
    void ActionsFinished(SubGoal completedGoal);
    void PlanAborted(GAction aborter, SubGoal fromGoal);

}
