using System.Collections.Generic;
using MelonLoader;
using BetterSpecialCustomers.QuestUtils.GenericUtils;




#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.Dialogue;
using ScheduleOne.SpecialCustomers;
using ScheduleOne.NPCs;
#elif IL2CPP
using Il2CppGameKit.Utilities.Types;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Dialogue;
using Il2CppScheduleOne.SpecialCustomers;
using Il2CppScheduleOne.NPCs;
#endif

namespace BetterSpecialCustomers.Patches.DialoguePatches
{
    // Adds one group leader's job options to the leader's dialogue menu: "ask for a job" and "report back".
    // A leader can have a second job (AltJob); one of the two is picked per visit.
    // The leader (and its DialogueController) is a single object reused for every group, so the options are added
    // once and each one checks that the current leader is this group's before showing.
    internal sealed class JobDialogue
    {
        public string LeaderId;
        public string AskText;
        public string HandInText;
        public string AltHandInText;
        public JobController Job;
        public JobController AltJob;
        public JobLines Lines;
        public JobLines AltLines;
        public float AskSeconds = 7f;
        public float HandInSeconds = 6f;
        public float AltChance = 0.5f;

        private SpecialCustomerLeader _leader;
        private readonly HashSet<int> _added = new HashSet<int>();

        // Called after the game sets up a group leader.
        public void Register(SpecialCustomerLeader leader)
        {
            _leader = leader;

            var controller = leader.DialogueHandler.GetComponent<DialogueController>();
            if (controller == null || !_added.Add(controller.GetInstanceID())) return;

            // The check is asked every time the menu opens, and the leader's ID changes with each group.
            DialogueChoiceUtil.Add(controller, AskText, () => leader.ID == LeaderId && CanAsk(), OnAsk); // CanAsk() checks both jobs
            DialogueChoiceUtil.Add(controller, HandInText, () => leader.ID == LeaderId && Job.IsReadyToHandIn(), OnHandIn);

            if (AltJob != null)
                DialogueChoiceUtil.Add(controller, AltHandInText, () => leader.ID == LeaderId && AltJob.IsReadyToHandIn(), OnAltHandIn);

            MelonLogger.Msg($"[quest] added the quest choices for leader '{LeaderId}'");
        }

        private void OnAltHandIn()
        {
            if (_leader != null) _leader.DialogueHandler.ShowWorldspaceDialogue(AltLines.HandInLine, HandInSeconds);
            AltJob.HandIn();
        }

        // You can ask for a job unless one is open right now.
        private bool CanAsk() => Job.CanAsk() && (AltJob == null || AltJob.CanAsk());

        private void OnAsk()
        {
            if (_leader == null) return;
            var group = NetworkSingleton<SpecialCustomerManager>.Instance.CurrentGroupData;
            var (job, lines) = PickJob();
            string line = job.Ask(group?.GroupId, lines);
            if (line != null) _leader.DialogueHandler.ShowWorldspaceDialogue(line, AskSeconds);
        }

        // Which job to ask about. Once one has been picked this visit, stick with it, so asking again can't give
        // a second try or a second job. Debug mode picks fresh every time, to make testing easier.
        private (JobController, JobLines) PickJob()
        {
            if (AltJob == null) return (Job, Lines);

            if (!JobController.DebugMode)
            {
                if (WasPickedThisVisit(Job)) return (Job, Lines);
                if (WasPickedThisVisit(AltJob)) return (AltJob, AltLines);
            }

            bool alt = UnityEngine.Random.value < AltChance;
            MelonLogger.Msg($"[quest] {LeaderId} picked {(alt ? "the second" : "the first")} job this visit");
            return alt ? (AltJob, AltLines) : (Job, Lines);
        }

        // True if this job has already been rolled for, taken or finished this visit.
        private static bool WasPickedThisVisit(JobController job)
        {
            var save = job.Save;
            return save != null && (save.OfferState != 0 || save.Accepted || save.Completed);
        }


        private void OnHandIn()
        {
            if (_leader != null) _leader.DialogueHandler.ShowWorldspaceDialogue(Lines.HandInLine, HandInSeconds);
            Job.HandIn();
        }
    }
}
