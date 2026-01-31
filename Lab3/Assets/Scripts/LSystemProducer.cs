using System.Collections.Generic;
using UnityEngine;

public struct LSystemStartingState
{
    public string axiom;
    public string[] rules;
    public float[] probabilityFactors;

    public int iterations;
    public int seed;
}

public struct LSystemState
{
    public LSystemStartingState startingState;

    public string currentString;
    public int currentIteration;
}

public class LSystemProducer : MonoBehaviour
{
    /* Assumptions:
     * - Rules are in the format "A=AB", meaning A is replaced by AB
     * - The axiom and rules only contain uppercase letters A-Z
     */

    public GameObject Renderer;

    private LSystemState lastSystem;

    private string ApplyRules(string input, string[] rules, float[] factors, int seed)
    {
        string newString = input.Clone() as string;

        for (int i = 0; i < newString.Length; i++)
        {
            char currentChar = newString[i];
            if (currentChar == ' ') continue;

            List<string> applicableRHSs = new List<string>();
            List<float> probabilityFactors = new List<float>();

            // See what rules are valid and applicable
            for (int j = 0; j < rules.Length; j++)
            {
                if (rules[j].Length < 3 || rules[j][1] != '=') continue;

                char LHS = rules[j][0];
                string RHS = rules[j].Substring(2);

                if (currentChar == LHS)
                {
                    // This rule is valid and applicable; add it as an option
                    applicableRHSs.Add(RHS);
                    probabilityFactors.Add(factors[j]); // Placeholder for probability factors
                }
            }

            if (applicableRHSs.Count == 0) continue;
            if (applicableRHSs.Count == 1)
            {
                // Only one applicable rule; apply it
                newString = newString.Remove(i, 1);
                newString = newString.Insert(i, applicableRHSs[0]);
                i += applicableRHSs[0].Length - 1; // Adjust index after insertion
                continue;
            }

            // If there are multiple applicable rules, choose one probabilistically

            string RHSToApply = "";

            // Choose based on probability factors
            // (Rule with factor 2 is twice as likely to be chosen as rule with factor 1)
            float totalFactor = 0;
            for (int k = 0; k < probabilityFactors.Count; k++)
            {
                totalFactor += probabilityFactors[k];
            }

            float randomValue = Random.Range(0.0f, totalFactor);
            for (int k = 0; k < probabilityFactors.Count; k++)
            {
                if (randomValue <= probabilityFactors[k])
                {
                    RHSToApply = applicableRHSs[k];
                    break;
                }
                randomValue -= probabilityFactors[k];
            }

            newString = newString.Remove(i, 1);
            newString = newString.Insert(i, RHSToApply);
            i += RHSToApply.Length - 1; // Adjust index after insertion
        }

        return newString;
    }

    public LSystemState PerformOneIteration(LSystemState previousState)
    {
        return new LSystemState
        {
            startingState = previousState.startingState,
            currentString = ApplyRules(
                previousState.currentString,
                previousState.startingState.rules,
                previousState.startingState.probabilityFactors,
                previousState.startingState.seed
            ),
            currentIteration = previousState.currentIteration + 1
        };
    }

    public LSystemState PerformAllIterations(LSystemStartingState startingState)
    {
        LSystemState currentState = new LSystemState
        {
            startingState = startingState,
            currentString = startingState.axiom,
            currentIteration = 0
        };
        for (int i = 0; i < startingState.iterations; i++)
        {
            currentState = PerformOneIteration(currentState);
        }
        return currentState;
    }
    
    public void SolveAndRenderLSystem(string axiom, string[] rules, float[] factors, int iterations, int seed)
    {
        LSystemStartingState startingState = new LSystemStartingState
        {
            axiom = axiom,
            rules = rules,
            probabilityFactors = factors,
            iterations = iterations,
            seed = seed
        };
        LSystemState finalState = PerformAllIterations(startingState);

        // Render the L - System as a foliage
        var foliageRenderer = Renderer.GetComponent<LSystemRenderer>();
        foliageRenderer.RenderLSystem(finalState);

        lastSystem = finalState;

        Renderer.GetComponent<LSystemRenderer>().RenderLSystem(lastSystem);
    }
}
