using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public enum AIStateType
    {
        Idle,
        Moving,
        Attacking,
        Defending,
        Stunned
    }

    public class AIStateMachine
    {
        private State currentState;
        //private bool hasInitializedInitialState = false;

        private readonly int historySize = 5;
        private readonly int substateHistorySize = 5;

        private readonly Queue<State> stateHistory = new Queue<State>();
        private readonly Queue<State> substateHistory = new Queue<State>();

        public IEnumerable<State> GetPreviousStates() => stateHistory.Reverse();

        public State GetCurrentState() => currentState;

        public State GetCurrentSubstate()
        {
            if (currentState == null)
                return null;

            var type = currentState.GetType();
            while (type != null)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(SuperState<>))
                {
                    var substateProperty = type.GetProperty("currentSubstate");
                    if (substateProperty != null)
                        return substateProperty.GetValue(currentState) as State;
                }

                type = type.BaseType;
            }

            return null;
        }

        public IEnumerable<State> GetPreviousSubstates() => substateHistory.Reverse();

        private readonly Dictionary<AIStateType, State> availableStates = new Dictionary<AIStateType, State>();

        public AIStateMachine(OvermorrowNPC npc, List<BaseIdleState> idleSubstates, List<BaseMovementState> movementSubstates, List<BaseAttackState> attackSubstates, List<BaseDefenseState> defenseSubstates)
        {
            availableStates[AIStateType.Idle] = new IdleState(idleSubstates, npc);
            availableStates[AIStateType.Moving] = new MovementState(movementSubstates, npc);
            availableStates[AIStateType.Attacking] = new AttackState(attackSubstates, npc);
            availableStates[AIStateType.Defending] = new DefendingState(defenseSubstates, npc);
            availableStates[AIStateType.Stunned] = new StunnedState(npc);

            SetInitialState();
        }

        public void RemoveSubstate<T>(AIStateType superstateType, T substate) where T : BaseState
        {
            if (availableStates.TryGetValue(superstateType, out var state))
            {
                var type = state.GetType();
                var method = state.GetType().GetMethod("RemoveSubstate", Type.EmptyTypes);

                if (method != null)
                {
                    var generic = method?.MakeGenericMethod(typeof(T));
                    generic?.Invoke(state, null);
                }
                else
                {
                    Main.NewText("method not found");
                }
            }
        }

        public void AddSubstate<T>(AIStateType superstateType, T substate) where T : BaseState
        {
            if (availableStates.TryGetValue(superstateType, out var state))
            {
                var type = state.GetType();
                var method = type.GetMethod("AddSubstate");

                if (method != null)
                {
                    method.Invoke(state, new object[] { substate });
                }
                else
                {
                    Main.NewText("method not found");
                }
            }
        }

        /*public void ForceSetSubstate(State substate, OvermorrowNPC npc)
        {
            foreach (var state in availableStates.Values)
            {
                if (state is SuperState<BaseState> superstate && superstate.ContainsSubstate(substate))
                {
                    superstate.SetSubstate(substate, npc);
                    RegisterSubstate(substate); // Optional: track it in substate history
                    return;
                }
            }

            Main.NewText("ForceSetSubstate failed: no superstate found for substate " + substate.GetType().Name, Color.Red);
        }
        */

        // This fucking shit doesnt work
        public void SetSubstate<T>(AIStateType superstateType, OvermorrowNPC npc) where T : State
        {
            if (!availableStates.TryGetValue(superstateType, out State rawState))
            {
                throw new Exception($"Superstate {superstateType} not found.");
            }

            dynamic dynamicSuperstate = rawState;
            State substate = ((IEnumerable<State>)dynamicSuperstate.Substates).FirstOrDefault(s => s is T);

            if (substate == null)
            {
                throw new Exception($"Substate of type {typeof(T).Name} not found in superstate {superstateType}.");
            }

            //ChangeState(superstateType, npc);

            //Main.NewText("set substate to " + substate.ToString());
            dynamicSuperstate.SetSubstate(substate, npc);
        }

        private bool HasSubstate(SuperState<BaseState> superstate, State substate)
        {
            return superstate.Substates.Any(s => s.GetType() == substate.GetType());
        }

        private void SetInitialState()
        {
            currentState = availableStates[AIStateType.Idle];
            currentState.Enter();
            stateHistory.Enqueue(currentState);

            //hasInitializedInitialState = false;
        }

        public void RegisterSubstate(State substate)
        {
            if (substate == null) return;

            if (substateHistory.Count >= substateHistorySize)
                substateHistory.Dequeue();

            substateHistory.Enqueue(substate);
        }

        public void ForceChangeState(AIStateType newState)
        {
            if (availableStates.TryGetValue(newState, out var nextState) && currentState != nextState)
            {
                currentState?.Exit();

                if (stateHistory.Count >= historySize)
                {
                    stateHistory.Dequeue();
                }

                currentState = nextState;
                currentState.Enter();

                stateHistory.Enqueue(currentState);
            }
        }

        public void ChangeState(AIStateType newState)
        {
            if (currentState?.CanExit ?? true)
                ForceChangeState(newState);
        }

        public void Update(OvermorrowNPC npc)
        {
            EvaluateState(npc);
            currentState?.Update();
        }

        public void EvaluateState(OvermorrowNPC npc)
        {
            if (!(currentState?.CanExit ?? true))
            {
                return;
            }

            // A threat reaction preempts Idle and Moving but never interrupts an attack.
            if (currentState is not AttackState && availableStates[AIStateType.Defending] is DefendingState defending && defending.AnyValid())
            {
                ChangeState(AIStateType.Defending);
                return;
            }

            if (npc.TargetingModule.HasTarget())
            {
                float distanceToTarget = Vector2.Distance(npc.NPC.Center, npc.TargetingModule.Target.Center);

                if (currentState is AttackState attackState)
                {
                    if (!attackState.HasValidAttack)
                    {
                        ChangeState(AIStateType.Moving);
                    }
                    else
                    {
                        return;
                    }
                }
                else
                {
                    if (currentState is MovementState moveState && !moveState.HasValidMovement)
                    {
                        ChangeState(AIStateType.Idle);
                        return;
                    }

                    if (distanceToTarget > (npc.TargetingModule.Config.AttackRadius?.GetMaxRadius() ?? 0f))
                    {
                        ChangeState(AIStateType.Moving);
                    }
                    else
                    {
                        ChangeState(AIStateType.Attacking);

                        if (currentState is AttackState newAttackState && !newAttackState.HasValidAttack)
                        {
                            ChangeState(AIStateType.Moving);
                        }
                    }
                }
            }
            else
            {
                if (npc.SpawnerID.HasValue)
                {

                }
                ChangeState(AIStateType.Idle);
            }
        }
    }
}
