using System;

namespace KujiKiri
{
    public static class ActivationFunctions
    {
        public static void ReLU(float[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] < 0f)
                    values[i] = 0f;
            }
        }

        public static float ReLUDerivative(float value)
        {
            return value > 0f ? 1f : 0f;
        }

        public static void Softmax(float[] values)
        {
            // Numerical stability: subtract max before exp
            float max = float.MinValue;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > max) max = values[i];
            }

            float sum = 0f;
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = (float)Math.Exp(values[i] - max);
                sum += values[i];
            }

            for (int i = 0; i < values.Length; i++)
            {
                values[i] /= sum;
            }
        }
    }
}
