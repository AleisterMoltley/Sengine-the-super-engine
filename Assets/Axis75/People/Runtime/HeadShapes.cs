using UnityEngine;
namespace Axis75
{
    // Serialized on FaceRig. Append entries to preserve saved selections.
    public enum HeadForm {
        Original, LongOval, FullOval, TaperedOval, FlatOval,
        HighOval, NarrowOval, CompactRound, WideRound, SoftRound,
        BroadSquare, ShortSquare, SharpSquare, SoftSquare, LongRectangle,
        SlimRectangle, WideRectangle, HighDiamond, SoftDiamond, LongDiamond,
        WideHeart, ShortHeart, LongHeart, FineHeart, Pear,
        ShortPear, LongPear, Angular, FineAngular, Sculpted,
        CompactTaper,
    }

    public sealed partial class FaceRig {
        [Header("Human head proportions")]
        public HeadForm headForm;
        [Range(0,1)] public float headWeight=1;
        public HeadForm secondHead;
        [Range(0,1)] public float headMix;

        // Signed tenths of each sculpt. Left and right share a profile.
        // Jaw, angle, zygoma, cheek, chin length / width / depth, nose projection /
        // width, vermilion fullness, brow curve and temple width.
        static readonly sbyte[,] profiles={
            {  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0,  0}, // Original
            { -4, -2, -1, -4,  9,  1,  4,  5,  1, -3,  2, -6}, // LongOval
            {  4, -3,  3,  8,  4,  4,  1, -4,  4,  7,  3,  3}, // FullOval
            { -7, -1,  3,  1,  4, -6, -3,  8, -6,  0, -3,  0}, // TaperedOval
            {  1, -6,  0,  5, -4,  6, -5, -8,  6, -3,  7,  3}, // FlatOval
            { -4,  0,  6, -5,  4,  0,  0,  2, -4,  4,  9,  5}, // HighOval
            { -7, -4, -7, -7,  5, -2,  5, -5, -7,  1,  1, -8}, // NarrowOval
            {  5, -4,  4,  6, -8,  6, -4, -4,  4,  6, -3,  4}, // CompactRound
            {  9, -3,  9, 10, -5,  8, -1, -6,  8,  2,  4,  8}, // WideRound
            {  3, -8,  2,  9, -6, -1, -6,  2, -2,  9,  6,  6}, // SoftRound
            { 10, 10,  5,  3, -2, 10,  6,  0,  5, -1, -7,  6}, // BroadSquare
            {  8,  7,  2,  5, -9, 10,  1, -6,  0, -4,  0,  0}, // ShortSquare
            {  8, 10,  5, -6,  1,  7,  8,  6, -6, -6,  4, -1}, // SharpSquare
            {  9,  5,  1,  8,  2,  6, -3, -3,  1,  5, -4,  5}, // SoftSquare
            {  6,  7, -1, -4, 10,  8,  4,  7,  0,  0, -2, -2}, // LongRectangle
            {  0,  7, -6, -5,  8,  6, -2,  5, -5,  4, -6, -7}, // SlimRectangle
            { 10,  8,  6,  4,  9,  9,  3, -5,  9,  6,  3,  7}, // WideRectangle
            { -6,  2, 10, -6,  5, -8,  4,  4, -3,  2,  7, -2}, // HighDiamond
            { -4, -4,  8,  3, -4, -6,  0, -4,  2,  8,  5, -1}, // SoftDiamond
            { -6,  3,  7, -8,  9, -5,  6,  8, -2, -3, -3, -5}, // LongDiamond
            { -8, -4,  7,  4, -3, -9,  1, -3,  5,  4,  7, 10}, // WideHeart
            { -6, -6,  4,  3, -9, -6,  4,  0, -7,  2, -2,  6}, // ShortHeart
            { -9, -1,  4, -2,  8, -8, -2,  6,  1,  5,  8,  7}, // LongHeart
            { -9, -5,  1, -4,  1, -9,  7,  3, -8, -5,  3,  5}, // FineHeart
            {  8,  4, -4,  8,  3,  5, -3,  1,  5,  3,  4, -8}, // Pear
            {  9,  2, -3,  6, -7,  7,  4, -7, -1,  5, -3, -7}, // ShortPear
            {  7,  6, -6,  0,  8,  5, -1,  8,  6, -4,  6, -9}, // LongPear
            {  4,  9,  8, -9,  2, -5,  7, -2,  2, -2, -5, -4}, // Angular
            { -4,  7, -1, -7,  0, -7,  4,  6, -7,  6,  8, -6}, // FineAngular
            {  6,  6,  9, -8,  7,  1, -2,  1,  5,  8,  7,  2}, // Sculpted
            { -5,  1,  0,  7, -8, -7, -3, -6, -5, -5,  0,  1}, // CompactTaper
        };
        public void SetHead(HeadForm form,float weight=1){
            headForm=form;headWeight=Mathf.Clamp01(weight);headMix=0;
        }
        internal static string IdentityKey(int j,bool negative)=>keys[HeadStart+2*j+(negative?1:0)];
        internal float IdentityWeight(int j){
            int Row(HeadForm h)=>(uint)h<profiles.GetLength(0)?(int)h:0;
            return .1f*Mathf.Clamp01(headWeight)*Mathf.Lerp(
                profiles[Row(headForm),j],profiles[Row(secondHead),j],headMix);
        }
        void ApplyHead(){
            for(int j=0;j<profiles.GetLength(1);j++){
                float value=IdentityWeight(j);
                Apply(HeadStart+2*j,value);Apply(HeadStart+2*j+1,-value);
            }
        }
    }
}
