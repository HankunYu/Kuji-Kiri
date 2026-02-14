using System;
using UnityEngine;

namespace KujiKiri
{
    public static class DtwAlgorithm
    {
        // Compute DTW distance between two sequences using squared Euclidean frame distance.
        // Uses 2-row memory optimization and Sakoe-Chiba band constraint.
        public static float ComputeDistance(float[][] seq1, float[][] seq2, int bandWidth = -1)
        {
            int t1 = seq1.Length;
            int t2 = seq2.Length;

            if (bandWidth < 0)
                bandWidth = Mathf.Max(1, (int)(0.1f * Mathf.Max(t1, t2)));

            // 2-row DP
            float[] prev = new float[t2];
            float[] curr = new float[t2];

            for (int j = 0; j < t2; j++)
                prev[j] = float.MaxValue;

            prev[0] = FrameDistance(seq1[0], seq2[0]);

            // Fill first row within band
            for (int j = 1; j < Mathf.Min(bandWidth + 1, t2); j++)
            {
                prev[j] = prev[j - 1] + FrameDistance(seq1[0], seq2[j]);
            }

            for (int i = 1; i < t1; i++)
            {
                for (int j = 0; j < t2; j++)
                    curr[j] = float.MaxValue;

                int jStart = Mathf.Max(0, i - bandWidth);
                int jEnd = Mathf.Min(t2, i + bandWidth + 1);

                for (int j = jStart; j < jEnd; j++)
                {
                    float cost = FrameDistance(seq1[i], seq2[j]);
                    float minPrev = float.MaxValue;

                    // (i-1, j)
                    minPrev = Mathf.Min(minPrev, prev[j]);
                    // (i, j-1)
                    if (j > 0) minPrev = Mathf.Min(minPrev, curr[j - 1]);
                    // (i-1, j-1)
                    if (j > 0) minPrev = Mathf.Min(minPrev, prev[j - 1]);

                    if (minPrev == float.MaxValue)
                        curr[j] = cost;
                    else
                        curr[j] = cost + minPrev;
                }

                // Swap rows
                (prev, curr) = (curr, prev);
            }

            // Normalize by path length
            return prev[t2 - 1] / (t1 + t2);
        }

        // LB_Keogh lower bound for early abandoning.
        // Uses precomputed upper/lower envelopes of the template.
        public static float LBKeogh(float[][] query, float[][] upper, float[][] lower)
        {
            float lb = 0f;
            int dim = query[0].Length;

            for (int i = 0; i < query.Length && i < upper.Length; i++)
            {
                for (int d = 0; d < dim; d++)
                {
                    float val = query[i][d];
                    if (val > upper[i][d])
                    {
                        float diff = val - upper[i][d];
                        lb += diff * diff;
                    }
                    else if (val < lower[i][d])
                    {
                        float diff = val - lower[i][d];
                        lb += diff * diff;
                    }
                }
            }

            int normLen = query.Length + upper.Length;
            return lb / normLen;
        }

        // Compute upper and lower envelopes for a template sequence
        // using a Sakoe-Chiba band of given width.
        public static (float[][] upper, float[][] lower) ComputeEnvelopes(float[][] sequence, int bandWidth)
        {
            int t = sequence.Length;
            int dim = sequence[0].Length;
            var upper = new float[t][];
            var lower = new float[t][];

            for (int i = 0; i < t; i++)
            {
                upper[i] = new float[dim];
                lower[i] = new float[dim];

                int jStart = Mathf.Max(0, i - bandWidth);
                int jEnd = Mathf.Min(t - 1, i + bandWidth);

                for (int d = 0; d < dim; d++)
                {
                    float maxVal = float.MinValue;
                    float minVal = float.MaxValue;

                    for (int j = jStart; j <= jEnd; j++)
                    {
                        float val = sequence[j][d];
                        if (val > maxVal) maxVal = val;
                        if (val < minVal) minVal = val;
                    }

                    upper[i][d] = maxVal;
                    lower[i][d] = minVal;
                }
            }

            return (upper, lower);
        }

        private static float FrameDistance(float[] a, float[] b)
        {
            float sum = 0f;
            for (int i = 0; i < a.Length; i++)
            {
                float diff = a[i] - b[i];
                sum += diff * diff;
            }
            return sum;
        }
    }
}
