# V4 scoring specification

These are product rules for learning. They do not estimate a hiring probability. The versioned implementation lives in Server/Measurement.cs, Study.cs and Tests/EvidenceTests.cs.

## Reading a result

- Each evaluated item is worth up to 100. Reviewed selections use exact set equality. Isolated programs get the percentage of hidden cases passed. Feedback-only responses are excluded from the mark while unscored. Required skips enter the mark as zero. With no evaluated or skipped items the mark is pending.
- Accuracy counts evaluated, answered items scoring at least 70. Combine counts before rounding. One correct answer followed by four correct out of nine gives 5/10, or 50%. A test with 100, 75 and a skip has a 58% mark and 2/2 accuracy. A fully correct test keeps its 100%.
- Private interview practice, CV terms, claimed levels, elapsed time, XP, incomplete work, provider failures, local text estimates and unreviewed drafts cannot establish proficiency. Feedback is available separately.
- V4 stores the question, scoring context, level, role and requirement weights at start and result at submission. Server-only snapshots contain answer keys. A previous submission remains a historical observation even when a new benchmark changes current fit. A change in role or level opens a different goal.

## Evidence and target fit

For a skill within a goal, group the last 90 days by stable item family. Take the first eligible response, replacing it only after an interval of at least seven days from the last exposure in that family. The breadth remains one. Mark a successful delayed response as retained. Preserve previous responses, including incorrect ones. A variant shares the original family. The comparison window is the preceding 90 days.

Average within each measured dimension. Combine the six published weight positions into knowledge (1 + 4), applied (2 + 3 + 5) and interview (6). Defaults are 45, 50 and 5. Renormalize among observed dimensions. With knowledge 80 and applied 60, the estimate is (80 × 45 + 60 × 50) / 95 = 69.47, displayed as 69. Role-level dimension means additionally weight each sampled skill by its published importance.

| Evidence | Display |
|---|---|
| None, or only expired observations | Not assessed, or Stale |
| Fewer than five independent tasks, fewer than two sessions or no applied task | Provisional, even at 1/1 |
| Sufficient evidence | Below 40 Needs Improvement, 40 Developing, 60 Proficient, 75 Advanced |
| 90 or more | Validation pending until ten families, three learner-local dates, two applied cases, 80% of competency weight sampled and a retained response. Then Expert |

Coverage adds the weights of sufficiently evidenced skills. Attainment adds the weights of sufficiently evidenced skills meeting the proficiency threshold. Divide each by the total weight. If two covered skills weigh 60 and 20 of a possible 100, and only the first meets target, coverage is 80% and attainment 60%. Every mandatory or core skill, at least 80% coverage and an evaluated practical are required for a definitive fit label. Earlier estimates are labelled as needing more evidence. Bands, windows, evidence requirements and target coverage are configurable. The evidence thresholds are policy choices pending independent calibration.

## Competition and cutover

Submitted assessment XP is the authoritative earned value. Compare positive ledger credits separately using the administrator reconciliation endpoint. Spending reduces the wallet only. The leaderboard filters public eligible learners and period before competition ranking. Ties of 120, 120 and 90 are ranked 1, 1 and 3. Search and paging happen after ranking. Movement compares with the cohort before today's UTC activity. Prior role attribution follows the earning goal. Missing legacy industry and profession are excluded from those filtered cohorts. Personal learning dates use the profile time zone.

V3 lacks immutable grading context. Its saved marks, XP, credentials and awards stay intact. The additive upgrade labels old data legacy and does not infer independent evidence from it. The cutover snapshot and the read-only reconciliation endpoint summarize counts and changes without granting awards. Historical single-choice corrections require impact preview and retain the original submission snapshot. Corrected marks and current evidence can therefore differ from the archived report.

