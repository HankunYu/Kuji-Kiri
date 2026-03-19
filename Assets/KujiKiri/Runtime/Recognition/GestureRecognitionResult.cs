namespace KujiKiri
{
    internal struct GestureRecognitionResult
    {
        public GestureLabel Label;
        public float Confidence;
        public bool IsLeftHand;

        public GestureRecognitionResult(GestureLabel label, float confidence, bool isLeftHand)
        {
            Label = label;
            Confidence = confidence;
            IsLeftHand = isLeftHand;
        }
    }
}
