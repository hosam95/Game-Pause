using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// The pieces that the screens are made of. To replace one, duplicate this asset and put your own prefab with the same
    /// component in its place.
    /// </summary>
    [CreateAssetMenu(menuName = "Game Pause/Prayer Screen Parts", fileName = "Prayer Screen Parts")]
    public sealed class PrayerScreenParts : ScriptableObject
    {
        [Header("A prayer")]
        public PrayerRow PrayerRow;
        [Tooltip("In the small list")]
        public PrayerRow SmallPrayerRow;

        [Header("Groups")]
        [Tooltip("With a margin, for text and buttons")]
        public GroupPart Section;
        [Tooltip("Without a margin, for the prayer rows")]
        public GroupPart Rows;
        public GroupPart Card;
        public GroupPart WarningCard;
        public GroupPart ChangesCard;
        [Tooltip("Side by side")]
        public GroupPart Line;

        [Header("Texts")]
        public TextPart Heading;
        public TextPart BigHeading;
        public TextPart Body;
        public TextPart Note;
        [Tooltip("Marks a section of the settings that the player changed")]
        public TextPart ChangedBadge;
        public NoticePart Notice;

        [Header("Controls")]
        public ButtonPart MainButton;
        public ButtonPart SecondButton;
        public ButtonPart Link;
        public ChoicePart Choice;
        public SegmentsPart Segments;
        public StepperPart Stepper;
        public FieldPart Search;
        public FieldPart Number;
    }
}
