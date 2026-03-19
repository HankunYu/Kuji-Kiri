namespace KujiKiri
{
    public struct HandGestureEventData
    {
        public string Label;
        public float Confidence;
        public bool IsLeftHand;
        public float Duration;

        public HandGestureEventData(string label, float confidence, bool isLeftHand, float duration = 0f)
        {
            Label = label;
            Confidence = confidence;
            IsLeftHand = isLeftHand;
            Duration = duration;
        }
    }
}
