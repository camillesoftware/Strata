# The potter’s household

Start a workshop trial in the WorldBuilder after choosing a settlement. A new trial reads that settlement’s people, food surplus, clay, fuel and keeper. Adopt a trial explicitly to pass it downstream. The author can inspect private evidence.

* **Jar and custody.** Compare a potter with an unreadable recipe. After a public demonstration with two workers and a common language, record the potter’s death and try an apprentice sale. Try a secret demonstration in another trial. Translation, imitation and independent attempts can fail. A bad translation always cracks the glaze. Two recovered shards can substitute for clay. Every firing uses one kiln-month and one fuel. An import needs an external seller and a carrier-month. Storage and abandonment refer to the latest jar. Older objects remain in Evidence.
* **School and patron.** Declaring a purse replaces the family’s funding for this trial. A lesson costs two coins and a portion, a workshop month one coin and a portion, and a verified experiment three coins, a portion, clay and fuel. Missing a shipment triggers a staffing review. Try disputed succession, alter allies and compare support. To demonstrate the result, make a jar as the learner. One documented achievement can earn at most one point above 90.
* **Magic and events.** Apply rules before advancing years. The scenario clock is independent of workshop months. A plant delivery needs declared cargo and a traveller. Preview and schedule separately. Cancel by number. Recurring events use a start year and an exclusive end year. A new source adds permanent output. Constant fixes the underlying natural output. Variable can fall from 100 to 4 over 250 years. An event window limits occurrences. It does not undo earlier deliveries or losses.

## Balance run

Run `dotnet run --project tools/TeachingChecks -c Release` with .NET 10. The offline checks include checkpoint replay, loss of knowledge, unsupported lessons, a custody gap, practice thresholds, access and supply, and cancelled and failed trips.

### Annual school intake · 16 December 2026

The original census trained one group for the entire experiment. Tutors stayed assigned through advanced projects and empty seats went unused. The annual census reopens places and lets experienced students work independently. The console runs both policies on the same weather and keeps the original run available through `Intake.SingleCohort`. No workshop or save fields have changed.

- **Staff and sites.** The experiment assumes one specialist post per 50 residents. Following the [settlement school](schools.js), three posts support ordinary work before the school hires instructors. Ore limits sites to the whole part of population × ore / 3,000. Each site supports one supervised learner and a separate bench for one independent project.
- **Admission.** An annual staffing review moves learners with skill 70 and 36 lessons to free benches. Places go to existing pupils first. New admissions come from untrained residents. A supervised month costs two portions in the census, one each for tutor and pupil. An independent month costs one. Surplus and weather limit total time. The separate individual workshop tracks the pupil’s food and the patron’s payment.
- **Continuity.** Initial instructors and students face a 0.6% annual mortality draw. A graduate can fill a vacant teaching post. Each living graduate counts once regardless of teaching duty. Lost staff can interrupt study. Method survival means a founding instructor or a learner with a demonstrated result remains. At seed 88 with 200 residents, ore 90 and agriculture 80, the single instructor dies in year two and the method is lost.
- **Eligibility.** The same practice curve applies to both policies. The trial assumes successful work with a demonstration after 120 months. A master must independently satisfy skill 90, 120 practice months, 36 lessons or 36 verified experiments, and a demonstration. Population targets are checked only after each run.

Seeds 1–10 cross ore 45/90 with agriculture 35/80 for populations 42, 850 and 2,400. Counts pool 30 annual censuses including years without a master. The independent check uses seeds 101–110 with the same four resource combinations at 42, 120, 200, 240, 275, 299, 300, 850, 1,999, 2,000, 2,400 and 5,000 residents.

| Annual intake | Master-years | Resident-years | Share |
| --- | ---: | ---: | ---: |
| Below 300 · seeds 1–10 | 0 | 50,400 | 0.000% |
| Intermediate · seeds 1–10 | 9,098 | 1,020,000 | 0.892% |
| At least 2,000 · seeds 1–10 | 26,820 | 2,880,000 | 0.931% |
| Below 300 · seeds 101–110 | 4,288 | 1,411,200 | 0.304% |
| Intermediate · seeds 101–110 | 33,492 | 3,778,800 | 0.886% |
| At least 2,000 · seeds 101–110 | 107,422 | 11,280,000 | 0.952% |

Both pooled samples meet the village target below 1/300 and the city target of 0.8–1.2%. The smallest two sizes have no formal places. At 275 and 299 residents the individual shares reach 0.435% and 0.400%. Changing the mix of settlements could change the pooled result. The console prints the counts by size and reports places, surplus, student time, independent time, admissions and method survival by resource combination.

### Original fixed cohort · 15 December 2026

Measured on Windows with SDK 10.0.102. Seeds 1–10 each cross ore 45/90 with agriculture 35/80. The same populations of 42, 850 and 2,400 contribute 30 annual counts each. Counts pool resident-years, including years without a master.

| Band | Master-years | Resident-years | Share |
| --- | ---: | ---: | ---: |
| Below 300 | 0 | 50,400 | 0.000% |
| Intermediate | 7,216 | 1,020,000 | 0.707% |
| At least 2,000 | 20,261 | 2,880,000 | 0.704% |

The city sample misses the 0.8–1.2% target. The village has no funded places under the trial staffing assumption of one teacher per 50 people. It meets the numerical bound but provides little evidence for larger villages. No trained person was removed to meet either target. The console prints total places, surplus, student months and method survival for each combination.

This is a controlled single-cohort study. Ore limits sites, weather and agriculture constrain lesson time, and each learner has stable aptitude and yearly mortality draws. New residents replace deaths without entering training. The workshop follows one designated learner and the glaze specialty. The school and magic controls are author experiments with declared funds and cargo. They do not run a regional economy or model individual magical abilities.
