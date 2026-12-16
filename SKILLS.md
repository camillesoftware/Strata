# Learning a trade

In a history with society enabled, skills belong to the person. Each trade has a score from 0 to 100. A weaver who becomes a farmer keeps the weaving skill and can return to the loom years later. Moving to another village carries the same record. Skill affects selection for work, productivity, craft quality, pay and the opportunity to teach.

## Read a life

- Look for an **apprentice** entry in the chronicle. The record contains the learner, the teacher, the trade, the village and the year.
- Follow the learner's subsequent appointments. A lesson gives them a better chance of filling a vacancy. Another trained local worker may still get the position.
- A **mastery** entry records the completion of two funded trials. Each person can hold one such distinction. They can still learn other trades.

| Score | Rank |
| --- | --- |
| 0 | Untrained |
| Above 0 and below 20 | Learner |
| 20 to below 45 | Practised |
| 45 to below 62 | Skilled |
| 62 to below 75 | Expert |
| 75 and above | Master |

## Teaching and learning

Children aged 11–14 can study with someone in their village. They keep their child status, use no production slot and produce no market goods. Family ties, a shared household, prior lessons, the child's aptitude and the teacher's proficiency affect the match. Children can reach at most 25 through these lessons.

From age 15 a worker learns from practice in their assigned trade. A worker below 45 can also learn from a more experienced local colleague. Teachers need at least 45 in their subject, a 12-point lead, an age of 21 or more and at least six years of seniority. A working teacher can guide one learner and spends 2% of their productive efficiency teaching. A retired person can teach two people in their strongest trade. Existing lessons receive priority while the teacher and learner remain eligible. Reassignment, migration or death can break that connection.

One month of successful production counts once, regardless of the number of batches. A closed or idle workshop earns no production experience. Carriers learn from months with actual departures. Merchants need transactions and carpenters need board use or construction. Other office holders gain experience in months of active service. Untreated illness, shortage pressure, age, aptitude and personal potential affect learning. Gains taper as proficiency rises. Skill persists through periods of inactivity.

Skills in related fields contribute a smaller hiring advantage. A sawyer's experience can help with a carpentry vacancy. Carrier proficiency gives a monthly capacity equivalent to 25–31 standard travel days. Individual markets still have route, cargo and budget limits.

## Paying for instruction

Informal food production lessons cost teacher time. Sponsored instruction also transfers fees, consumes provisions and often uses a trade input or a finished sample. A working producer can receive a paid annual lesson from another practitioner within 1,900 road minutes. This separate arrangement allows neighbouring workers with equivalent or higher skill to share knowledge. A visiting instructor and pupil each give up some output. The learner only accrues taught months for successful work. Priests, scholars and archivists use [paid courses](SCHOOLS.md).

Independent practice can reach 60 in primary food work and carrying. Other trades can reach 48 after 84 months of work. Paid study for 24 months opens higher ranks. Going beyond 61 also requires high aptitude, longer training or a formal qualification. A skilled worker can teach without becoming a master.

After 84 working months and 36 sponsored months, an expert farmer or gatherer can specialise in seed selection, herb cultivation or introduced medicinal plants. Seed selection raises farm productivity. A medicinal plant specialist can tend an additional small herb crop or improve gathering where the plant grows. A farmer who already chose a specialty keeps it when another crop arrives.

Only an active producer aged at least 25 with skill 62+, 84 successful working months and 24 supervised months can start a mastery trial. The examiner, materials, paid sponsorship, two trial years and admission limits are described in [Realms](REALMS.md). Ordinary practice stops at 74.9. Successful completion confers 80, with further improvement possible.

## Saves and simulation

A new history estimates the prior skills of adult arrivals from their starting tenure. Enabling the system on an existing history estimates the skills of surviving workers from recorded job durations. Those estimates are capped at 60. New mastery requires simulated practice. People who already died before the system was enabled have no reconstructed skills.

The saved person record includes `skills` and `training` by trade, current `study`, local `mentor` or paid `visit` instructor ID, annual `gain`, `practiceMonths` and any `mastery`. Children's lessons are separate from productive practice. The chronicle retains earlier teachers. The family model handles parentage and residence. A shared address can make teaching more likely without automatically transferring knowledge at birth.

Run `node --test skills.test.js` for the mentorship, migration, retirement, practice, career change, public service, legacy and replay checks. Learning rates and thresholds are adjustable game assumptions. No claim of historical demographic calibration is implied.
