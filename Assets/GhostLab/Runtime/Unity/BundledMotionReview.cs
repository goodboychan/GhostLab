using System;
using Newtonsoft.Json;
using UnityEngine;

namespace GhostLab
{
    [Serializable] internal sealed class BundledMotionReview
    {
        internal const string Id="6d6b11e089ba473d9480349a268104b1";
        public SavedReview card;
        public ReviewNotes.Reply reply;
        public MotionFact[] facts;
        public bool Matches(MotionFact[] current)=>MotionEvidence.SameFacts(current,facts);
        public static BundledMotionReview Load(RecordedPlayback sample)
        {
            var asset=Resources.Load<TextAsset>("SO101/example-motion-notes");
            if(!asset)return null;
            var bundle=JsonConvert.DeserializeObject<BundledMotionReview>(asset.text);
            if(bundle?.card==null || bundle.card.id!=Id || !bundle.card.Valid() || bundle.card.runId!=sample.RunId ||
                Math.Abs(bundle.card.duration-sample.Duration)>1e-6 || bundle.reply?.version!=1 ||
                string.IsNullOrWhiteSpace(bundle.reply.model))return null;
            var current=MotionEvidence.Extract(sample,bundle.card.start,bundle.card.end);
            return bundle.Matches(current)&&MotionEvidence.ValidLines(current,bundle.reply.lines)?bundle:null;
        }
    }
}
