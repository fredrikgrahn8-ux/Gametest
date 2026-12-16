# VLM-as-judge reliability for visual/aesthetic quality of images and 3D assets (state of evidence, Dec 2026)

Method note: ~18 tool calls. Numbers come from fetched abstracts/HTML pages or search-result summaries; where a figure came only from a search snippet or a secondary summary it is marked "(snippet)". Papers with arXiv IDs 2604-2609 are 2026 preprints I could only read at abstract level; treat them as unreviewed. The MLLM-as-a-Judge PDF could not be parsed directly; its numbers come from the arXiv HTML v3. I did not obtain primary-source numbers for Q-Align, VQAScore/GenAI-Bench, Q-Bench, PickScore or ImageReward (see Gaps). Nothing here tests Claude models specifically except where a paper says so (none found); most evidence is GPT-4V/Gemini Pro Vision/Qwen-VL era.

## 1. Pairwise vs absolute scoring vs rubric/checklist: which agrees best with humans?

### Takeaway
Across benchmarks, pairwise comparison is the setting where VLM judges agree best with humans. Absolute scoring and batch ranking are clearly worse (MLLM-as-a-Judge). For 3D assets, GPT-4V pairwise + Elo reached ~0.79 pairwise agreement with human choices and Kendall's tau 0.71 at the method-ranking level (GPTEval3D), better than CLIP/PickScore/aesthetic baselines but not by a wide margin on every criterion. Per-criterion separate questions beat one joint prompt in GPTEval3D's ablation. The best 2026 3D evidence says a fixed six-view RGB rig plus binary defect checks is a cost-effective default, and the best judge still trails trained human labelers.

### Cited Findings
- MLLM-as-a-Judge (ICML 2024) tested 11 MLLMs on 3 settings (score, pair comparison, batch ranking). Abstract: models show "remarkable human-like discernment" in pair comparison but "significant divergence" from humans in scoring and batch ranking. — [arXiv 2402.04788](https://arxiv.org/abs/2402.04788); [ICML page](https://proceedings.mlr.press/v235/chen24h.html)
- Same paper, Table 2 averages: GPT-4V pair-comparison accuracy 0.636 with ties / 0.773 without ties; Gemini 0.509 / 0.615. Scoring Pearson similarity GPT-4V 0.490, Gemini 0.304. Batch ranking normalized Levenshtein distance (lower is better) GPT-4V 0.361, Gemini 0.432. Human-agreement (Table 3): GPT-4V score 0.699, pair 0.793, batch 0.621; Gemini 0.677 / 0.724 / 0.469. The paper is internally inconsistent on GPT-4V pair agreement (79.3% vs 78%). — [arXiv HTML v3](https://arxiv.org/html/2402.04788v3)
- Consistency over six repeated runs (Table 4, average agreement / MCC): GPT-4V score 0.796/0.611, pair 0.836/0.675, batch 0.679/0.418; Gemini score 0.531/0.054, pair 0.781/0.547, batch 0.629/0.338. I.e. repeated pointwise scoring from Gemini was near-random in MCC terms; pairwise was the most self-consistent. — [arXiv HTML v3](https://arxiv.org/html/2402.04788v3)
- GPTEval3D (CVPR 2024): GPT-4V compares two 3D assets (2x2 grid of rendered views, RGB + normal maps) against user-defined criteria and pairwise outcomes are turned into Elo ratings; GPT-4V also generates the evaluation prompts. — [CVPR page](https://openaccess.thecvf.com/content/CVPR2024/html/Wu_GPT-4Vision_is_a_Human-Aligned_Evaluator_for_Text-to-3D_Generation_CVPR_2024_paper.html); [arXiv 2401.04092](https://arxiv.org/html/2401.04092v2)
- GPTEval3D Table 1 (Kendall's tau of method-level ranking vs expert ranking), GPT-4V vs best baselines: Alignment 0.821 (CLIP-E 0.813), Plausibility 0.641 (PickScore 0.484), Text-Geo coherency 0.564 (CLIP-E 0.581 is better), Texture details 0.821 (Aesthetic-E 0.813), Geometry details 0.795 (Aesthetic-S 0.744), average 0.710 vs Aesthetic-S 0.671, CLIP-E 0.628, PickScore 0.562. Note: this is ranking of whole generation *methods* over many samples, not per-asset judging. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)
- GPTEval3D Table 2 (agreement with human pairwise choices): GPT-4V avg 0.789 vs Aesthetic-score baseline 0.769, PickScore 0.720, CLIP 0.693. Per criterion GPT-4V: Align 0.810, Plausibility 0.826, Text-Geo 0.729, Texture 0.843, Geometry 0.735 (third on geometry detail; the aesthetic baseline gets 0.780). So the margin over a cheap aesthetic scorer is ~2 points on average and geometry is the weak spot. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)
- GPTEval3D ablation (normalized L1 to expert choice probabilities over 78 comparisons, lower better): separate per-criterion queries improved alignment (0.451 vs 0.518) and plausibility (0.597 vs 0.672) over the joint prompt at the cost of more API calls; RGB drives texture judgments, normals are needed for geometry; emphasizing normals hurt; 1 view helped low-level criteria (geometry 0.438 vs 0.510) but hurt global ones (alignment 0.592 vs 0.518); 3x3 views did not help; vertical flip of the image hurt badly (e.g. alignment 0.764); horizontal flip hurt moderately. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)
- 3D-DefectBench (2026 preprint, abstract only): 9 binary defects across geometry, texture, prompt adherence; 12 VLMs; 84 inference designs in a factorial study over VLM, camera protocol, visual input, prompt schema. Findings: model choice is the dominant source of variation in agreement with human labels; a compact six-view RGB protocol performs about as well as denser view sets and as setups with depth/normal channels; best of 12 VLMs still trails trained human labelers; agreement drops sharply from expert-agreement labels to noisier "silver" labels (texture especially); binary judges catch most defects humans flag as severe. — [arXiv 2607.10826](https://arxiv.org/abs/2607.10826)
- Cross-model VLM-judge protocol for single-image 3D mesh quality (June 2026 preprint): fixed 24-view headless render rig, two independent VLM judge families, query both presentation orders and keep only order-consistent verdicts. Inter-judge Cohen's kappa = 0.66 (judge-vs-judge, not vs humans). Render-space CLIP similarity was at chance as a proxy; geometry-validity statistics tracked the judge only when defects were visually salient. Search-result summary says ~26% of raw verdicts flip with presentation order (sample-dependent) (snippet; not confirmed in the abstract). — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)
- Q-Align (2023, older): trains large multimodal models on discrete text-defined rating levels ("excellent/good/fair/poor/bad") rather than numeric scores; the authors report this outperforms direct-score variants and reaches state of the art on IQA, IAA, VQA. SRCC/PLCC values not retrieved. — [arXiv 2312.17090](https://arxiv.org/abs/2312.17090)
- HPSv3 (ICCV 2025): VLM-based (Qwen2-VL) preference model trained on HPDv3 (about 1.08M text-image pairs / 1.17M pairwise comparisons per the paper's v2; the ICCV abstract cites a different count). Repo README: preference accuracy 76.9 on HPDv3 vs 65.6 PickScore and 63.8 HPSv2 (snippet, README of the official repo). Note this is a *trained* preference model on text-to-image outputs, not a zero-shot general VLM prompt. — [arXiv 2508.03789](https://arxiv.org/abs/2508.03789); [GitHub ModelTC/HPSv3](https://github.com/ModelTC/HPSv3)
- TASTE (2026 preprint): two panels of five professional designers ranked outputs of four text-to-image models over nine criteria; designer agreement is "significant but moderate"; off-the-shelf VLM judges and dedicated T2I scorers "fail to reach majority agreement with the designer panel"; a small MLP trained on TASTE narrows the gap to the single-rater ceiling. — [arXiv 2605.20731](https://arxiv.org/abs/2605.20731)
- AesBench (2024; 15 MLLMs): "only rudimentary aesthetic perception"; GPT-4V 72.08% on aesthetic perception, 70.16% on empathy, but only 50.86% on three-grade aesthetic *assessment* (chance 33%) (snippet from project GitHub; column alignment in the table was unclear). UNIAA-Bench reports composition as the hardest perceptual dimension, most models below 60% (snippet). — [arXiv 2401.08276](https://arxiv.org/abs/2401.08276); [GitHub yipoh/AesBench](https://github.com/yipoh/AesBench); [arXiv 2404.09619](https://arxiv.org/pdf/2404.09619)
- A 2026 validation on harmful geometry in image-to-3D reports moderate VLM-human alignment, Spearman >0.5 for Qwen and >0.4 for Gemini (snippet only). — [arXiv 2605.09606](https://arxiv.org/pdf/2605.09606)
- Eval3D (2025): interpretable fine-grained 3D evaluator, geometric-consistency metric reported 36% better alignment with human judgments than all baselines (snippet; this is a tool-based metric, not a zero-shot VLM prompt). — [arXiv 2504.18509](https://arxiv.org/pdf/2504.18509)

### Inferences
- For a first-pass judge, structure the task as (a) pairwise comparison between the candidate and a reference/previous approved asset, and (b) a small set of separate, binary, criterion-specific questions, rather than one holistic 1-10 score. Pairwise is best supported; per-criterion separate queries are supported by the GPTEval3D ablation; binary defect checks by 3D-DefectBench's finding that binary judges catch most severe defects.
- Scoring absolute quality directly is the least reliable option in the MLLM-as-a-Judge data (Gemini scoring was near-random in repeat consistency). If an absolute number is wanted, use ordinal levels (Q-Align style: excellent/good/fair/poor/bad) instead of 1-100.
- Because GPTEval3D's margin over a plain aesthetic scorer is small and weakest on geometry, a VLM is more valuable for semantic/compositional questions (does it read as a sword? is the silhouette readable?) than as a general "beauty" scalar.
- Model choice dominates (3D-DefectBench); pipeline choices are second-order, so re-measure with whichever model is actually used (Claude models were not tested in any source I found).

### Gaps
- No primary-source numbers retrieved for Q-Bench, Q-Align SRCC/PLCC, VQAScore/GenAI-Bench, PickScore, ImageReward, UNIAA, 3DGen-Bench (search for the combined query returned irrelevant hits; individual follow-ups not run).
- No head-to-head of pairwise vs rubric/checklist vs absolute inside a single 3D benchmark was found; 3D-DefectBench's abstract does not say whether it varied that, and I only read the abstract.
- No source tested Claude as judge for aesthetic quality.
- Whether MLLM-as-a-Judge's pairwise advantage holds on *style/aesthetic* (rather than instruction-following) tasks is not isolated.

## 2. Known biases and mitigations

### Takeaway
Position bias is real and measurable for VLM judges and the standard mitigation (judge both orders, keep only order-consistent verdicts) is widely adopted; verbosity/length inflates scores; small VLMs show score inflation/sycophancy independent of order; images themselves can inject bias (text in image inflates scores). Chain-of-thought is not a guaranteed fix: in MLLM-as-a-Judge, multi-step CoT made pairwise accuracy worse.

### Cited Findings
- Position bias metric as used for VLM judges: fraction of pairs whose verdict is unchanged when image order is flipped (TASTE). Numerical value not available in the abstract. — [arXiv 2605.20731](https://arxiv.org/abs/2605.20731)
- 3D-mesh VLM-judge protocol: judge each pair in both orders and discard order-dependent verdicts; snippet reports ~26% of raw verdicts flip with order. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451) (the 26% figure from search summary, not confirmed in the abstract)
- Text-LLM background: "Judging the Judges" (Shi et al.) shows position bias of capable judges is not random noise and varies by task and judge; in later versions argues self-enhancement effects largely reduce to position bias driven by quality gaps. Language Model Council defines position bias as 1 minus pairwise positional consistency. These are text-LLM studies; the transfer to VLMs is by methodology only. — [arXiv 2406.07791](https://arxiv.org/html/2406.07791v9); [arXiv 2406.08598](https://arxiv.org/pdf/2406.08598)
- MLLM-as-a-Judge: LLaVA reproduced the prompt order "ABCD" in 88.2% of batch-ranking answers; adding length to answers raised scores by an average 0.6 (GPT-4V) and 0.75 (Gemini) points; no figure was found for egocentric (self-preference) bias in the pages read. — [arXiv HTML v3](https://arxiv.org/html/2402.04788v3)
- MLLM-as-a-Judge: 3-step CoT *reduced* GPT-4V pairwise accuracy (w/o tie) from 0.806 to 0.728 and Gemini's from 0.723 to 0.377 on the subset in Table 5; batch ranking also worsened. Hallucination rates remained substantial on the Hard subset (Table 7). — [arXiv HTML v3](https://arxiv.org/html/2402.04788v3)
- GPTEval3D ablation: flipping the image (horizontal/vertical) worsened agreement with experts, i.e. verdicts are sensitive to layout perturbation; paper discusses position bias and hallucination qualitatively only. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)
- SycoPhantasy (2026, small open-weight VLMs scoring fantasy character portraits): score inflation independent of response order; sycophancy rate 6-22%; inverse correlation of model size with sycophancy (r = -0.96); recommends 7B+ models; proposes a "Bluffing Coefficient" checking whether a score is backed by cited visual evidence. — [arXiv 2604.24346](https://arxiv.org/pdf/2604.24346) (search summary of abstract)
- 2025 study of image-modality biases in LVLM judges for T2I: visual manipulations such as embedding the generation instruction in the image inflate judge scores; shows pairwise setting also affected. — [arXiv 2505.15249](https://arxiv.org/html/2505.15249v1) (snippet)
- VLM sycophancy generally: VLMs often accept user pushback contradicting the image; tone and dialogue length matter. — [arXiv 2410.11302](https://arxiv.org/pdf/2410.11302)
- GPTEval3D finding that views help: RGB for texture, normal maps for geometry (a mitigation for geometric insensitivity), but denser views (3x3) did not help over 2x2. 3D-DefectBench finds six RGB views as good as denser or depth/normal setups. These two partly conflict on whether normals help; 3D-DefectBench is newer, with a broader model set. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2); [arXiv 2607.10826](https://arxiv.org/abs/2607.10826)
- Render-space CLIP similarity was at chance as a judge proxy for mesh quality, so do not use CLIP score as a cheap cross-check. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)

### Inferences
- Mitigations with real support: (1) judge every pair in both orders and only accept agreeing verdicts, treating disagreement as "tie / unclear" and escalating to the owner (3D-mesh protocol); (2) multiple views, fixed camera rig, same rig for both assets (GPTEval3D, 3D-DefectBench); (3) separate per-criterion queries (GPTEval3D); (4) two judge families as a cross-check (kappa 0.66 between judges in 2606.18451 shows even two strong models disagree on a third of verdicts beyond chance); (5) require the judge to cite visible evidence for a score (Bluffing Coefficient idea).
- Not supported (do not assume it works): long chain-of-thought reasoning before the verdict (hurt in MLLM-as-a-Judge, though that was a 2024 setup and a specific CoT format); rotating/flipping images; text overlays or captions in the image, which can bias scores (image-modality bias paper).
- Anchoring on text descriptions: the image-modality-bias evidence and the length bias suggest that the prompt/asset description should be kept minimal and neutral and the judge asked about what is visible first; I found no direct measurement of anchoring on a text description for a VLM judge, so this is inference.
- "Blind to which is newer" is a reasonable randomisation (randomise A/B and use neutral labels) but I found no study that tests recency or "new = better" bias in VLM judges.

### Gaps
- No quantitative VLM-specific self-preference study found (the search returned only text-LLM work).
- No measured numbers for the effect of cropping/zooming, reference images or a chain of focused questions on agreement for aesthetic judging; only GPTEval3D/3D-DefectBench view-set ablations.
- Position-bias magnitude for modern (2026) frontier VLMs on image pairs not retrieved beyond the 26% snippet.

## 3. Calibrating to one person's taste

### Takeaway
Zero-shot VLMs predict crowd taste (average ratings) well but individual taste poorly; the 2026 evidence says that a few ratings (about 10) give a modest gain and 100 more, and that methods using the VLM's internal probabilities or hidden states plus a learned prior beat few-shot text prompting. For a single owner with a small number of accept/reject decisions, expect only a modest lift in agreement.

### Cited Findings
- Undertone (2026 preprint, abstract): personalizes frozen VLM aesthetic judges using the probabilities they assign to each rating level and their internal state; learns a Gaussian prior over how individuals depart from the crowd; a new user's few ratings select among known departures in one closed-form update, no training. Spearman on PARA: prior alone (0 user ratings) 0.640; with 10 ratings 0.648; with 100 ratings 0.676; best published results with 10 / 100 ratings were 0.581 / 0.620. Gains largest where taste differs from the crowd (+0.067 for the least-agreeing raters at 100 ratings; +0.206 on LAPIS artworks vs +0.037 overall). Zero-shot, the judges predict PARA's average scores at 0.835 Spearman. Per-person models fit from scratch fail with ten ratings. — [arXiv 2609.27110](https://arxiv.org/abs/2609.27110)
- "What do VLMs encode for personalized image aesthetics assessment?" (Findings of ACL 2026): linear regression on VLM hidden states to predict individual scores substantially outperforms text-output methods such as few-shot prompting or fine-tuning (per abstract summary). — [ACL Anthology](https://aclanthology.org/2026.findings-acl.1706/); [arXiv 2604.11374](https://arxiv.org/pdf/2604.11374)
- Yun and Choo (ECCV 2024): task-vector customization, treating general aesthetic/quality datasets as auxiliary regression tasks to avoid overfitting few user samples (few-shot PIAA). — [arXiv 2407.07176](https://arxiv.org/html/2407.07176v1)
- PreferThinker (2025): reasoning-based personalized preference assessment framework; dataset PreferImg-CoT has 60,000 user samples. — [arXiv 2511.00609](https://arxiv.org/pdf/2511.00609v3)
- Wang et al. (2026): user profiles as context for zero-shot personalization, "competitive" on recent benchmarks (snippet). — [arXiv 2604.17233](https://arxiv.org/abs/2604.17233)
- TASTE: even trained preference models only approach the single-rater ceiling, and designers' own agreement with each other is only "moderate," which bounds how well any judge can match one person. — [arXiv 2605.20731](https://arxiv.org/abs/2605.20731)

### Inferences
- Key point for this project: taste data is low-N. Evidence that about 10 ratings moves a good crowd-prior judge by only ~0.01 Spearman (Undertone) suggests the lift from a handful of accept/reject examples is small; the larger value comes from a strong generic prior plus written criteria that capture the owner's recurring complaints.
- Few-shot prompting with approved/rejected image examples is the natural approach for an API-only agent (no access to hidden states). The ACL-2026 linear-probe result says text-output few-shot is the weaker route, but I found no direct measurement of few-shot image exemplars with Claude/GPT/Gemini, so this is a hypothesis to test on the owner's own decisions.
- Practical approach: accumulate owner decisions (with a short reason) as a labelled set and measure the agent's agreement on a held-out portion each time, to find how much exemplars/criteria help for this owner; PIAA literature gives no reliable N for this.

### Gaps
- I only read the abstract of Undertone and snippets of the others; their methods for few-shot prompting baselines were not seen.
- No source on how many accept/reject (binary) or pairwise choices are needed; the PIAA literature works with scalar ratings.
- No evidence on transfer to 3D game-asset renders; all personalised work found is on photos/artwork (PARA, LAPIS).

## 4. What VLMs detect in renders: objective defects vs subjective quality

### Takeaway
VLMs are better at salient, semantically legible issues and at technical-quality/colour-light perception than at fine geometry or composition, and are worst at subjective aesthetic grading. For 3D, binary judges catch most severe defects but not subtle ones; defects not visible from the chosen views cannot be caught at all.

### Cited Findings
- 3D-DefectBench: binary VLM judges catch most defects humans flag as severe; best of 12 still below trained human labelers; texture agreement degrades sharply on noisier labels. — [arXiv 2607.10826](https://arxiv.org/abs/2607.10826)
- Geometry-validity statistics tracked the VLM judge only when defects were visually salient and were at chance on ambiguous contrasts, which suggests that VLM verdicts on subtle geometric flaws are themselves unreliable or unverifiable. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)
- GPTEval3D: GPT-4V is relatively strong on texture details (pairwise agreement 0.843) and plausibility (0.826) and weakest on geometry details (0.735, below the aesthetic-score baseline 0.780). — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)
- AesBench: GPT-4V strong on technical quality and colour/light (secondary summary), weak at aesthetic *assessment* (50.86% 3-way, near chance by authors' framing); UNIAA-Bench: composition the hardest dimension, models mostly <60% (snippet). — [arXiv 2401.08276](https://arxiv.org/abs/2401.08276); [GitHub yipoh/AesBench](https://github.com/yipoh/AesBench); [arXiv 2404.09619](https://arxiv.org/pdf/2404.09619)
- DB-3DME (2026 preprint): 2,619 synthetic meshes with human Geometry and Prompt Adherence ratings; visual encoding of the 3D representation is a key factor; fine-tuning Qwen-2.5-VL-7B's vision encoder (LM frozen) substantially outperforms pretrained VLMs (no numbers in abstract). — [arXiv 2606.10142](https://arxiv.org/abs/2606.10142)
- Harmful-geometry validation (2026): VLM alignment with humans moderate (Spearman >0.5 Qwen, >0.4 Gemini) (snippet). — [arXiv 2605.09606](https://arxiv.org/pdf/2605.09606)
- GPTEval3D: view layout matters (flipping a view degrades agreement), implying judgement of shape/orientation depends on conventional presentation. — [arXiv 2401.04092v2](https://arxiv.org/html/2401.04092v2)

### Inferences
- Likely-good targets for the agent (from the pattern across sources, not measured per defect): obvious missing/floating pieces, gross proportion errors, whether the silhouette is readable as the intended object, colour/lighting problems, texture presence/quality. Likely-poor targets: sub-centimetre-scale clipping and thin gaps, texture stretch at a distance, exact proportions, and subtle style fit.
- Because binary judges catch severe issues, the best pairing is a defect checklist whose answers are "yes/no/can't see" with a visible-evidence statement and rig views chosen so that a defect would be visible (silhouette views, side/top/front, a close crop of each joint). Optionally add programmatic checks (mesh validity, bounding boxes) for what VLMs cannot see, but those proxies were weak alone (2606.18451).
- None of the sources measure clipping, floating parts, texture stretching or lighting errors individually. Per-defect accuracy for these is not available.

### Gaps
- No per-defect-type accuracy for clipping, holes, floating parts, proportions, silhouette readability, texture stretching or lighting errors; 3D-DefectBench's full-text per-category table was not read.
- No evidence on stylised/procedural game assets specifically (benchmarks use text-to-3D generator output or scanned objects).
- No Anthropic/OpenAI/Google documentation was retrieved on vision limitations; I did not search it.

## 5. Abstain vs forced verdict with confidence

### Takeaway
Verbalized confidence from VLMs is systematically overconfident and not fixed by scaling or CoT; judge-style or hallucination-aware calibration helps only in early-stage research. Order-swap consistency and inter-judge agreement are better abstention signals than self-reported confidence.

### Cited Findings
- Groot and Valdenegro-Toro (2024): GPT-4V and Gemini Pro Vision lean overconfident when verbalizing confidence; Gemini much worse (ECE 38.4 vs 11.3 for GPT-4). — [arXiv 2405.02917](https://arxiv.org/html/2405.02917v1) (search summary; I did not open the paper)
- Broad evaluation of verbalized calibration across commercial and open VLMs; reasoning ("thinking with images") models show notable calibration improvements; proposes two-stage visual-confidence-aware prompting. — [arXiv 2505.20236](https://arxiv.org/pdf/2505.20236) (abstract-level)
- Medical-VQA study (2026): overconfidence persists across families and is not fixed by scaling or by CoT/verbalized-confidence prompting; hallucination-aware calibration improves calibration and AUROC. — [arXiv 2604.02543](https://arxiv.org/pdf/2604.02543)
- 2026 comparison of token-probability vs verbalized confidence on six multimodal benchmarks (ECE, AUROC); and a study that small VLMs "know when they are wrong but cannot say so" (internal confidence better than stated). — [arXiv 2604.17274](https://arxiv.org/html/2604.17274v1); [arXiv 2607.22034](https://arxiv.org/pdf/2607.22034) (titles/abstracts only)
- Abstention baselines for VLM OCR errors: token probability, self-consistency voting, verbalized confidence, "VLM-as-judge says True/False"; verbalized described as generally better calibrated than raw token probability (secondary summary). — [arXiv 2511.19806](https://arxiv.org/pdf/2511.19806)
- Repeat-run consistency itself varies by model: Gemini pointwise scores had MCC 0.054 across six runs, GPT-4V 0.611 (see section 1). — [arXiv HTML v3](https://arxiv.org/html/2402.04788v3)

### Inferences
- Using the stated confidence as a number would be unreliable; better signals of "ask the human" are: verdict flips when A/B order is swapped, disagreement between repeated runs or between two different judge models (kappa 0.66 even when both are strong), and a judge unable to cite visible evidence.
- A "try to judge, never refuse" policy is compatible with the evidence if the output is graded: forced pick + a categorical confidence (consistent across swap / flipped / low-evidence) rather than a probability; use the owner's accept/reject history to calibrate what each category's hit rate actually is.
- This is inference: I found no study that directly compares abstaining vs forced verdict for aesthetic judging.

### Gaps
- No study of abstention vs forced choice for aesthetic/3D-asset judging.
- Calibration evidence concerns VQA/medical/OCR tasks and 2024-era models; Claude-model calibration on aesthetic judgments is unmeasured in what I found.
- Calibration numbers beyond Groot and Valdenegro-Toro's ECE were not verified at primary source.
