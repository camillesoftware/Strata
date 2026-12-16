# Priests, scholars and archivists

A full post requires a qualification, a place to work, food and a vacancy. Competence alone cannot confer a post. These figures are simulation assumptions for a sparse frontier, with substantial variation expected across regions and years.

| Calling | Funded years | Annual tuition | Extra annual rations | Service |
| --- | ---: | ---: | ---: | --- |
| Priest | 5 | 14 coins | 2 | Shrine and nearby parishes |
| Scholar | 8 | 26 coins | 4 | School and regional instruction |
| Archivist | 4 | 12 coins | 2 | Council hall at a ruler's seat |

## The first teachers

In year 26 a limited group of adult arrivals aged 26–46 bring prior training. The census explicitly records these credentials as prior study. Intake is bounded by population and capped at six priests, two scholars and two archivists. No two prior graduates enter the same village. Some remain in another occupation while waiting for a vacancy.

When the system is enabled on a later save, no one receives an automatic credential. If the entire country lacks a qualified teacher for a course, a visiting instructor may be hosted. On fresh histories this requires a working guildhall or council hall. Later saves introducing the system may also host a visitor at a storehouse. The sponsoring village pays an extra 20 coins per year to the local adult providing lodging. The visitor provides a temporary outside teaching service.

## Sponsorship and interruptions

A village can sponsor a promising resident aged 15–26. The learner can continue an ordinary occupation while taking seasonal lessons. A prior course keeps its earned credit through relocation or interruption. Study stops if a village cannot fund the fee, spare the rations, support learners or find a reachable teacher. Continuations get priority and must finish before age 42. Training costs are additional to the learner's ordinary consumption.

Teachers must be qualified, reachable by the road network within 1,500 minutes and located in a settlement supporting learners. Scholars can teach three students per year. Other teachers can guide one. Priests can teach archive studies. Scholarship also supports training in the other disciplines. Local training can use an existing staffed building. Lessons across villages incur a travel allowance of two coins per started 480 road minutes. Tuition is transferred from the sponsor's treasury to the teacher's personal purse. No coins enter or leave the economy.

Each paid year records a teacher or visitor, host settlement, place of instruction, payment recipient, fee and rations consumed. A newly qualified resident can take a post the following year. Posting depends on residence and local conditions, so a graduate need not work in their discipline.

## Institutions and scarcity

The country supports at most roughly one active priest per 420 residents and one scholar per 1,900, rounded to the nearest whole number. Priests are spaced apart and can serve other villages within 1,150 road minutes. A seat can retain one archivist at an active council hall. A shrine requires three boards and a school four. A crowded town can fit a dedicated room into an existing guildhall or storehouse for the same materials. Damaged buildings can interrupt service.

The food plan limits posts to a quarter of specialist slots, preserving at least three slots for other trades. No posts are available if the settlement cannot support learners. Funding each study year must leave at least a month of food in reserve. No one can simultaneously hold a teaching post and rule. A shrine or school that fell into ruin can reopen after a two-board restoration when a qualified resident takes the post. The system allows teacher shortages and lost traditions.

For a reproducibility check run `node --test schools.test.js`. The tests cover skilled arrivals, food constraints, tuition payments, forced interruptions, visiting instruction, career restrictions and save replay.
