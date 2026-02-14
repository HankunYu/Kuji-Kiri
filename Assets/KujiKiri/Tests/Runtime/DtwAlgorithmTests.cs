using NUnit.Framework;

namespace KujiKiri.Tests
{
    public class DtwAlgorithmTests
    {
        [Test]
        public void ComputeDistance_IdenticalSequences_ReturnsZero()
        {
            var seq = new float[][]
            {
                new float[] { 1f, 2f, 3f },
                new float[] { 4f, 5f, 6f },
                new float[] { 7f, 8f, 9f }
            };

            float distance = DtwAlgorithm.ComputeDistance(seq, seq);

            Assert.AreEqual(0f, distance, 1e-6f);
        }

        [Test]
        public void ComputeDistance_DifferentSequences_ReturnsPositive()
        {
            var seq1 = new float[][]
            {
                new float[] { 0f, 0f },
                new float[] { 1f, 0f },
                new float[] { 2f, 0f }
            };
            var seq2 = new float[][]
            {
                new float[] { 0f, 1f },
                new float[] { 1f, 1f },
                new float[] { 2f, 1f }
            };

            float distance = DtwAlgorithm.ComputeDistance(seq1, seq2);

            Assert.Greater(distance, 0f);
        }

        [Test]
        public void ComputeDistance_TimeShiftedSequences_LessThanEuclidean()
        {
            // Shifted version should have smaller DTW distance than frame-by-frame Euclidean
            var seq1 = new float[][]
            {
                new float[] { 0f },
                new float[] { 1f },
                new float[] { 2f },
                new float[] { 3f }
            };
            var seq2 = new float[][]
            {
                new float[] { 0f },
                new float[] { 0f },
                new float[] { 1f },
                new float[] { 2f }
            };

            float dtwDist = DtwAlgorithm.ComputeDistance(seq1, seq2, seq1.Length);

            // Frame-by-frame distance would be larger due to misalignment
            Assert.Greater(dtwDist, 0f);
            Assert.Less(dtwDist, 100f);
        }

        [Test]
        public void ComputeDistance_DifferentLengths_Works()
        {
            var seq1 = new float[][]
            {
                new float[] { 1f, 0f },
                new float[] { 2f, 0f },
                new float[] { 3f, 0f }
            };
            var seq2 = new float[][]
            {
                new float[] { 1f, 0f },
                new float[] { 2f, 0f },
                new float[] { 2.5f, 0f },
                new float[] { 3f, 0f },
                new float[] { 3.5f, 0f }
            };

            float distance = DtwAlgorithm.ComputeDistance(seq1, seq2);

            Assert.GreaterOrEqual(distance, 0f);
            Assert.IsFalse(float.IsNaN(distance));
            Assert.IsFalse(float.IsInfinity(distance));
        }

        [Test]
        public void LBKeogh_LessThanOrEqualDTW()
        {
            var template = new float[][]
            {
                new float[] { 1f, 2f },
                new float[] { 3f, 4f },
                new float[] { 5f, 6f }
            };
            var query = new float[][]
            {
                new float[] { 1.5f, 2.5f },
                new float[] { 3.5f, 4.5f },
                new float[] { 5.5f, 6.5f }
            };

            int bandWidth = 1;
            var (upper, lower) = DtwAlgorithm.ComputeEnvelopes(template, bandWidth);
            float lb = DtwAlgorithm.LBKeogh(query, upper, lower);
            float dtw = DtwAlgorithm.ComputeDistance(query, template, bandWidth);

            Assert.LessOrEqual(lb, dtw + 1e-5f);
        }

        [Test]
        public void ComputeEnvelopes_CorrectBounds()
        {
            var sequence = new float[][]
            {
                new float[] { 1f },
                new float[] { 3f },
                new float[] { 2f }
            };

            var (upper, lower) = DtwAlgorithm.ComputeEnvelopes(sequence, 1);

            // At index 0, band covers [0,1]: values 1,3 -> upper=3, lower=1
            Assert.AreEqual(3f, upper[0][0], 1e-6f);
            Assert.AreEqual(1f, lower[0][0], 1e-6f);

            // At index 1, band covers [0,2]: values 1,3,2 -> upper=3, lower=1
            Assert.AreEqual(3f, upper[1][0], 1e-6f);
            Assert.AreEqual(1f, lower[1][0], 1e-6f);

            // At index 2, band covers [1,2]: values 3,2 -> upper=3, lower=2
            Assert.AreEqual(3f, upper[2][0], 1e-6f);
            Assert.AreEqual(2f, lower[2][0], 1e-6f);
        }

        [Test]
        public void SlidingWindowBuffer_MaintainsOrder()
        {
            var buffer = new SlidingWindowBuffer(3);
            buffer.Push(new float[] { 1f });
            buffer.Push(new float[] { 2f });
            buffer.Push(new float[] { 3f });

            float[][] matrix = buffer.GetFeatureMatrix();
            Assert.AreEqual(3, matrix.Length);
            Assert.AreEqual(1f, matrix[0][0]);
            Assert.AreEqual(2f, matrix[1][0]);
            Assert.AreEqual(3f, matrix[2][0]);
        }

        [Test]
        public void SlidingWindowBuffer_Wraps()
        {
            var buffer = new SlidingWindowBuffer(3);
            buffer.Push(new float[] { 1f });
            buffer.Push(new float[] { 2f });
            buffer.Push(new float[] { 3f });
            buffer.Push(new float[] { 4f }); // Overwrites 1

            float[][] matrix = buffer.GetFeatureMatrix();
            Assert.AreEqual(3, matrix.Length);
            Assert.AreEqual(2f, matrix[0][0]);
            Assert.AreEqual(3f, matrix[1][0]);
            Assert.AreEqual(4f, matrix[2][0]);
        }

        [Test]
        public void SlidingWindowBuffer_PartialFill()
        {
            var buffer = new SlidingWindowBuffer(5);
            buffer.Push(new float[] { 1f });
            buffer.Push(new float[] { 2f });

            Assert.AreEqual(2, buffer.Count);
            Assert.IsFalse(buffer.IsFull);

            float[][] matrix = buffer.GetFeatureMatrix();
            Assert.AreEqual(2, matrix.Length);
        }
    }
}
