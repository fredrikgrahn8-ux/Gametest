# Generate–critique–refine loops for procedural/AI 3D content, and measurable proxies for visual quality and variety (as of December 2026)

Scope note: a C# procedural generator in Godot 4 (lathe/sweep/extrude parts plus a grammar) builds weapons, armour, vehicles and houses. A non-programmer owner approves from contact sheets. Style: "true and austere". Sources were read through WebFetch/WebSearch on 2026-12-16. Where I only saw a search snippet, not the paper itself, I say so. Items marked (background, unverified) come from general knowledge and are not sourced.

## Q1. Visual self-critique loops: structure, iterations, plateau, failure modes

### Takeaway
Every loop that works pairs a generator that emits code (Blender Python) with a separate visual evaluator, and in the best-measured ones the evaluator compares candidate renders against a target image, pairwise, rather than critiquing freely. Gains are real but come with weak verifiers: the best VLM verifier agrees with humans 0.66 of the time (random = 0.5, human-human = 0.79). Iteration depth is rarely ablated, and published plateaus are thin evidence.

### Cited Findings

**BlenderAlchemy (Huang, Yang, Guibas; ECCV 2024)**
- Structure: an edit generator G proposes b program variants per iteration, alternating "tweak" (neighbourhood of the best program) and "leap" (whole program space) sets. A visual state evaluator V compares two renders pairwise in a tournament, O(log b) queries per iteration. The previous iteration's best is kept as a candidate so the search can revert. — [BlenderAlchemy arXiv](https://arxiv.org/html/2404.17672v1)
- Main setup: 8 hypotheses per iteration for 4 iterations (d=4, b=8), GPT-4V for generation and evaluation, DALL-E-3 for "imagined" reference images. — [same](https://arxiv.org/html/2404.17672v1)
- Depth/breadth ablation with total generator calls fixed at 32 (d×b): 1×32, 2×16, 4×8, 8×4, 16×2, 32×1 give LPIPS 0.64, 0.54, 0.52, 0.50, 0.52, 0.59 and photometric 0.066, 0.066, 0.049, 0.050, 0.056, 0.087. The authors call 8×4 or 4×8 "a sweet-spot"; both extremes (pure breadth, pure depth) are worse. Single values, no error bars. — [same](https://arxiv.org/html/2404.17672v1)
- Ablations at edit 4 (CLIP ViT-B/32): full system 28.2; without vision in generator and evaluator 25.7; BlenderGPT 25.2; without reversion 25.8; without tweak 26.6; without leap 27.8. — [same](https://arxiv.org/html/2404.17672v1)
- Failure modes reported: GPT-4V hallucinates imports of non-existent libraries (handled by rejection sampling on execution errors); cost "just under $3 per material"; edit-only (never shown generating from an empty scene); tweak/leap restrictions enforced only by prompt; demonstrated only on procedural materials and lighting. — [same](https://arxiv.org/html/2404.17672v1)

**BlenderGym (Gu et al.; CVPR 2025)**
- 245 hand-made start/goal Blender scene pairs in five tasks (object placement, lighting, procedural material, blend shape, procedural geometry); scored by image and 3D metrics, no human or AI judge. — [BlenderGym arXiv](https://arxiv.org/html/2504.01786v1), [CVPR page](https://openaccess.thecvf.com/content/CVPR2025/html/Gu_BlenderGym_Benchmarking_Foundational_Model_Systems_for_Graphics_Editing_CVPR_2025_paper.html)
- Reference system: brainstormer picks the most significant visual difference between start and goal renders and proposes up to five instructions; a code editor turns them into an edited script, in parallel with breadth b; the verifier compares each pair's renders to the goal render and winners meet pairwise; d=3, b=4; the paper reports no depth ablation. — [BlenderGym arXiv](https://arxiv.org/html/2504.01786v1)
- Verifier-vs-human alignment: best model Claude-3.5-Sonnet 0.66, inter-human 0.79, random 0.5. Human-user vs VLM gap on blend-shape PL (x10^-3): human 0.934, GPT-4o 9.140, Claude-3.5-Sonnet 12.79. — [same](https://arxiv.org/html/2504.01786v1)
- Verifier scaling: rerunning verification k times on shuffled candidates (k = 1..64) makes metrics fall as verification compute rises; scaled InternVL2-8B beat unscaled or slightly scaled GPT-4o and Claude 3.5 Sonnet. At low total query budgets generation diversity matters more; at high budgets a higher verification share is better. — [same](https://arxiv.org/html/2504.01786v1)
- Failure modes: generator misses subtle differences or hallucinates ones that do not exist; code edits irrelevant to the identified difference, especially in scripts over 80 lines; open-source models except MiniCPM failed to produce executable Blender Python on more than 75% of geometry instances; verifiers fail to separate good from poor edits, and Qwen "consistently favor[s] the second edit candidate" regardless of order. — [same](https://arxiv.org/html/2504.01786v1)

**VIGA (Yin et al., Jan 2026; Berkeley/MPI)**
- Loop: write, run, render, compare, revise. Separate generation tools (make_plan, execute_code, get_scene_info, get_better_assets) and verifier tools (set_camera, investigate, set_keyframe, set_visibility). Sliding-window memory of the last L iterations; max_iterate_round = 10 for quantitative runs and 100 for qualitative. No plateau curve or average rounds reported; no formal ablation without verifier or memory. — [VIGA arXiv](https://arxiv.org/html/2601.11109v1)
- Gains on BlenderGym over one-shot: 26.88% (GPT-4o best-of-1), 48.86% (best-of-4), 22.64% (Qwen3-VL-8B best-of-1), 42.88% (best-of-4), mean 35.32%. BlenderBench headline 124.70%. — [same](https://arxiv.org/html/2601.11109v1)
- Stated limits: "bounded by the intrinsic capabilities of base VLMs and the fidelity of inspection tools, which can miss fine geometric details"; long horizons strain context; GPT-4o struggles to move the camera to see the whole scene. — [same](https://arxiv.org/html/2601.11109v1)
- Note: the paper's appendix mentions Gemini-1.5-Pro/Claude-3.5-Sonnet while tables list Gemini-2.5-Pro/Claude-Sonnet-4 (internal inconsistency, flagged by the fetch). — [same](https://arxiv.org/html/2601.11109v1)

**LL3M (Aug 2025)**
- Six agents (planner, retrieval, coding, critic, verification, user proxy) in three teams (creation, auto-refinement, user-guided refinement). The critic renders m = 5 views, passes them with a fixed prompt to a VLM and outputs critiques with suggested fixes (example: "The legs aren't attached to the seat"). Auto-refinement averages "about 6 minutes"; each user edit "about 38 seconds"; about 59% of user edits needed one instruction, others 3 to 4 follow-ups. — [LL3M arXiv](https://arxiv.org/html/2508.08228v1)
- The agent ablation (adding agents) is qualitative only; no separate ablation of the critic. The one quantitative ablation is retrieval (BlenderRAG): complex operations 5.86 vs 1.20, errors 2.43 vs 3.29, on 17 objects. — [same](https://arxiv.org/html/2508.08228v1)
- Failure: auto-refinement does not fix everything (watering-can handles stay disconnected); VLMs "may still struggle to accurately identify spatial artifacts". — [same](https://arxiv.org/html/2508.08228v1)

**SceneCraft (Hu et al., Google; ICML 2024)**
- Scene-graph blueprint, Blender script generation, an inner loop where a multimodal reviewer looks at the render and says which constraints are unsatisfied, and an outer loop that distils reusable functions into a library. Iteration counts N_inner/N_outer are not given in the text I read; the code is not released. — [SceneCraft arXiv](https://arxiv.org/html/2403.01248v1), [PMLR](https://proceedings.mlr.press/v235/hu24g.html)
- Ablation (Table 1): learned library CLIP-SIM 48.3 / constraint score 64.5; minus inner loop 32.8 / 26.1; minus relation graph 19.4 / 3.2. The text's "38.4 drop" is measured from the 64.5 row, not from the full system (88.9 per the fetch). Human study 22 responses, 10 pairs, SceneCraft vs BlenderGPT win rates 74.5-83.6% across fidelity, composition and aesthetics. Small study. — [same](https://arxiv.org/html/2403.01248v1)
- Admitted: "the agent often does not produce the correct layout outright". — [same](https://arxiv.org/html/2403.01248v1)

**SceneAssistant (Mar 2026)**
- ReAct loop, max 20 steps, sees only the current render plus action history, with labels and an axis overlay and a BVH collision warning. Versus a no-visual-feedback one-shot JSON baseline: layout correctness 7.600 vs 6.255, object quality 7.277 vs 5.673, human preference 65.00% vs 26.82%; but the baseline also drops the Action API, so the comparison is confounded. 30 scenes, 10 raters each. — [SceneAssistant arXiv](https://arxiv.org/html/2603.12238v1)
- Failures: builds everything first then adjusts instead of incrementally; rarely moves the camera ("overconfidence"); malformed assets pass its checks; cannot always judge simple relations such as whether a chair faces a table. — [same](https://arxiv.org/html/2603.12238v1)

**3DCodeBench (2026) - procedural 3D by code with 12 frontier VLMs**
- Two error-feedback retries lifted executability 0.692 to 0.972, mostly Blender 5.0 API fixes; coding-agent harnesses lifted executability 0.747 to 0.973 but conditional shape metrics barely moved (SigLIP-2 -0.010, Chamfer +0.001, Uni3D -0.003). So loops that fix errors do not make geometry "better". — [3DCodeBench arXiv](https://arxiv.org/html/2606.01057v1)
- Thinking budget "helps lightweight reasoners but saturates early on frontier models"; more input views N=1..4 barely moved SigLIP-2 (at most 0.012 per backbone). — [same](https://arxiv.org/html/2606.01057v1)
- Failures: "disconnected or floating 3D geometric components"; Opus 4.7 gave "simplistic, floating primitives". The excerpt I read had no numbers for the visual self-critique loop (Appendix D.2 not read). — [same](https://arxiv.org/html/2606.01057v1)

**L3GO (Yamada et al., ICLR 2024)**
- Part-by-part construction in Blender via SimpleBlenv, whose feedback is geometric (bounding boxes, whether parts intersect or leave gaps) rather than a picture. Reported better than GPT-4, ReAct and Reflexion on ShapeNet-style meshes and on their UFO benchmark (human + GPT-4V evaluation). (Snippet-level only; paper not fetched.) — [L3GO arXiv](https://arxiv.org/abs/2402.09052)

**3D-GPT, Holodeck (no render-critique loop in what I saw)**
- 3D-GPT: three agents (conceptualization, task dispatch, modelling) that extract parameter values for procedural functions and emit Blender Python. Snippets do not describe a render-feedback loop. — [3D-GPT arXiv](https://arxiv.org/html/2310.12945v2)
- Holodeck: GPT-4 writes spatial constraints, then a solver optimises layout from 50K+ Objaverse assets; 680 participants in user studies. Snippets do not describe a render-feedback critic; this is constraint solving. — [Holodeck arXiv](https://arxiv.org/html/2312.09067v2)

**MeshCoder (NeurIPS 2025)**
- Not a critique loop: a point-cloud-to-Blender-code model (LoRA-finetuned Llama-3.2-1B), about 1M objects over 41 categories in the paired dataset; targets human-made objects. Relevant as "output is editable code", the same representation as your recipes. — [MeshCoder arXiv](https://arxiv.org/html/2508.14879v1)

**Not covered:** LLMR and Blender-MCP-style agents: not searched or fetched, no claim made.

### Inferences
- The only quantified, consistent pattern: generate several candidates, pick with a pairwise comparison against a target, repeat for ~3-4 rounds. Where depth was ablated (BlenderAlchemy, equal budget) a mid-point beat both pure breadth and pure depth. For your use, a bounded loop (roughly 3-4 rounds, 4-8 candidates, always keeping the incumbent as a candidate) is what the evidence supports; evidence for longer loops is absent, not negative.
- A loop fixes executability much more reliably than it fixes look (3DCodeBench). In your setting the generator is deterministic code with parameters, so executability is not the problem; the loop's added value would be in parameter and recipe selection, which is the part those papers measured least.
- The verifier is the weak link (0.66 vs 0.79 human; position bias). Order-swapped double querying and cross-model verdicts are cheap mitigations that the literature on VLM judges supports (see Q2).
- Most of these systems edit or build a scene toward a target; none I found treats "austere, true proportions" as the target. A reference image or style board would be your only target-like input.

### Gaps
- LLMR, Blender-MCP agents, Infinigen-related LLM work, and further 2026 successors (e.g. Blender-based agents beyond VIGA, SceneAssistant, 3DCodeBench): not searched in depth.
- No source found that studies aesthetic or on-style critique of hard-surface assets specifically; all measure task fidelity to a target or text.
- Iteration plateaus (when does round N+1 stop helping) are not reported in any paper I read, with the exception of BlenderAlchemy's equal-budget d×b table.
- SceneCraft iteration counts, L3GO numbers and LL3M's critic-only effect were not available.

## Q2. Reference/target image or style board versus free critique

### Takeaway
Evidence favours a target image or an explicit rubric over free critique, but it is indirect: no paper ran a clean reference-vs-free ablation on a style judgement. Pairwise comparison, order swapping, two judge families and a small set of views are the reliable VLM-judge practices.

### Cited Findings
- BlenderAlchemy: removing "imagined" reference images (generated by DALL-E-3 from the text) lowers CLIP scores at every step (edit 4: 26.9 vs 28.2 ViT-B/32); authors say abstract language alone "lead[s] to poorer edits". — [BlenderAlchemy arXiv](https://arxiv.org/html/2404.17672v1)
- BlenderGym and VIGA give the generator a start/goal image pair and the verifier compares candidate renders to the goal render; it is a target-image setting by design. — [BlenderGym](https://arxiv.org/html/2504.01786v1), [VIGA](https://arxiv.org/html/2601.11109v1)
- VLM-judge reliability: a reproducible protocol with a fixed 24-view headless rig, two independent judge families and order-consistent verdicts only gives Cohen's kappa 0.66 between families; geometry validity is "only a weak signal on average"; render-CLIP is "at chance"; the authors advise against geometry or CLIP proxies as optimisation targets. Preprint, not peer reviewed. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)
- Related preprints report that about 26% of raw verdicts flip when presentation order is swapped; a judge shown a reference plus a seven-image panel answered purely by position (100% order flips) in one model. Judges' views: Gaussian-splat renders hid geometry defects, normal-map montages worked better. (Search-result summaries of arXiv 2606.20364 and 2606.18451; not read in full.) — [arXiv 2606.20364](https://arxiv.org/pdf/2606.20364), [arXiv 2606.18451](https://arxiv.org/pdf/2606.18451)
- 3D-DefectBench: judge model is the dominant source of variation (mean partial pseudo-R² 3.0e-3, ahead of visual input, prompt schema and camera protocol); a compact six-view oblique RGB turntable with a rubric-guided checklist prompt ranked first (macro MCC 0.150 geometry, 0.082 texture); best geometry MCC 0.298 on the expert split vs 0.519 for a held-out expert. Texture defects (misplaced or overlapping texture, noise) are undercalled; pose or placement mismatch nearly undetected (precision 0.00, recall 0.05); binary judges surface severe defects but cannot grade severity (precision falls from 0.354 to 0.102 at the Major target). Colour-free inputs (depth, normals) scored worse, possibly because labels came from RGB renders. — [3D-DefectBench via alphaxiv](https://www.alphaxiv.org/abs/2607.10826.md)
- GPTEval3D (CVPR 2024): GPT-4V as a pairwise judge on user-defined criteria, converted to Elo; reports strong alignment with human preference. Their repo asks for 120 views per asset and had GPT-4V rate limits of 20 requests/min, 100/day (2024 values). — [GPTEval3D paper](https://openaccess.thecvf.com/content/CVPR2024/html/Wu_GPT-4Vision_is_a_Human-Aligned_Evaluator_for_Text-to-3D_Generation_CVPR_2024_paper.html), [repo](https://github.com/3dtopia/gpteval3d)
- Embedding similarity agrees with humans on a 3D-by-code benchmark: SigLIP-2 view similarity correlates with the 3DCodeArena Elo at Pearson r = 0.964 and DINOv3 has the highest rank correlation (Spearman 0.972); executability is the weakest correlate. — [3DCodeBench](https://arxiv.org/html/2606.01057v1)

### Inferences
- Two nominal contradictions are resolved by task: render-CLIP is "at chance" for ranking mesh quality of single-image-to-3D outputs (2606.18451) but SigLIP-2/DINOv3 view similarity correlates highly with human preference for prompt-following in 3DCodeBench. Embedding similarity is a good detector of "is this the thing" and a poor detector of "is this well made".
- For your case, the VLM should be given a short checklist (the art-direction lines), six or fewer views on a plain background, a reference only if it is one image, asked pairwise (A/B) in both orders, and its verdict used only if consistent. Ask for defect detection, not a score.
- Severity grading and subtle texture/placement errors are exactly where VLMs are weakest; reserve those for the owner.

### Gaps
- No direct ablation of free critique versus style-board reference for style conformance (as opposed to geometry/prompt fidelity).
- The two judge-reliability preprints were read at abstract/summary level and are not peer reviewed (dates 2026-06/07).

## Q3. Measurable proxies (silhouette, proportion, detail density, colour, embeddings, variety, mesh checks) and available tools

### Takeaway
Embedding distances (DINO/SigLIP/CSD/DreamSim) and expressive-range histograms are established and scriptable; geometry validity is a weak, bimodal signal; and I found no published, validated metric for silhouette readability, form hierarchy or "70/30" detail distribution, so those must be built (simple image or mesh statistics) and calibrated against the owner's own approvals.

### Cited Findings

**Silhouette / squint / value grouping**
- Practitioner tests are qualitative: fill in black and step back (can you still tell what it is), line up 3-4 silhouettes and see whether any two are confusable, and squint to check class or archetype. The one article found is low-quality practitioner guidance; I found no standard quantitative formula. — [freegamesprites silhouette test](https://freegamesprites.com/pt/news/sprite-silhouette-test-character-readability)
- A search for quantitative silhouette distinctiveness returned only an unrelated paper on game-level similarity metrics, which notes that metric choice is often based on designer intuition rather than empirical data. — [arXiv 2402.18728](https://arxiv.org/html/2402.18728v1)

**Embedding similarity / style consistency**
- CSD (Somepalli et al., ECCV 2024): a style-descriptor model trained on LAION-Styles with multi-label contrastive plus self-supervised loss, initialised from CLIP ViT-B/L. The authors' hypothesis: single-image style similarity below 0.5 indicates absence of an artist's style and above 0.8 strongly indicates presence (empirical, not a validated standard). A 2026 paper argues raw CSD cosine can mislead and that prior works use it only to rank. — [CSD arXiv](https://arxiv.org/html/2404.01292v1), [2026 critique](https://arxiv.org/pdf/2605.09030)
- DreamSim (Fu et al., NeurIPS 2023): ensemble of pretrained vision features tuned on NIGHTS (20k synthetic triplets with human similarity judgements); captures layout, pose and semantic content beyond pixel/texture metrics; focuses on foreground objects. Code licence MIT (repo page); weight licence not stated on the page; paper text licence CC BY-NC-SA. — [DreamSim](https://arxiv.org/html/2306.09344v3), [repo](https://github.com/ssundaram21/dreamsim)
- DINOv3: code and weights under the "DINOv3 License" (terms not read; commercial-use status unverified). — [DINOv3 repo](https://github.com/facebookresearch/dinov3)
- 3DCodeBench: SigLIP-2 and DINOv3 view similarity correlate with human Elo (r = 0.964, rho = 0.972). — [3DCodeBench](https://arxiv.org/html/2606.01057v1)
- Render-CLIP "at chance" and geometry validity "only a weak signal" for single-image-to-3D mesh quality ranking. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)

**Variety / sameness**
- "10,000 bowls of oatmeal" (Kate Compton): content that is mathematically unique but perceptually the same; usually cited as a warning against claims of variety. Described in Rabii & Cook's paper on Kolmogorov complexity as one of the best-known idioms in procedural generation. I did not reach Compton's original essay; the often-quoted line "I can easily generate 10,000 bowls of plain oatmeal, with each oat being in a different position" comes via a course reading, unverified. Related Game Developer coverage of her talk "Practical Procedural Generation for Everyone". — [Rabii & Cook](https://ar5iv.labs.arxiv.org/html/2305.02131), [Game Developer](https://gamedeveloper.com/design/practical-procedural-generation-for-everyone-)
- Expressive range analysis (Smith & Whitehead 2010): define description metrics (linearity, leniency, density for platformer levels), sample many outputs, visualise the generative space as 2D histograms, then study parameter effects. — [Smith & Whitehead PDF](https://www.pcgworkshop.com/archive/smith2010analyzing.pdf), [Bazzaz & Cooper 2025 summary](https://arxiv.org/html/2504.05334v1)
- Extensions: corner plots for more than two metrics (Summerville 2018); generative shift analysis (Hervé et al. 2023) for how distributions move when generator or parameters change; MAP-Elites feature spaces (Alvarez et al. 2020); Bazzaz & Cooper 2025 add systematic exploration of under-represented cells. Limits: effectiveness depends on chosen metrics, and it is static. — [arXiv 2504.05334](https://arxiv.org/html/2504.05334v1)

**Mesh-level checks**
- trimesh: MIT licence, `is_watertight`, winding/normals checks, boolean ops via Manifold3D or Blender; its own booleans are called a weak point. No self-intersection check was described in the pages I saw. Python, so usable from CI scripts but not from C#/Godot directly. — [trimesh on PyPI](https://pypi.org/project/trimesh/)
- Geometry-validity features (manifoldness etc.) are "bimodal": significant on visible defects, at chance on ambiguous contrasts. — [arXiv 2606.18451](https://arxiv.org/abs/2606.18451)

**Not found (no source)**: proportion-ratio checks against real reference dimensions; 70/30 or primary/secondary/tertiary detail-density metrics; colour/value histogram statistics as style predictors; thin-wall detection tools; licence of Manifold, CGAL, libigl, MeshLab, LPIPS, OpenCLIP (background, unverified: LPIPS BSD-2, OpenCLIP MIT-style, trimesh MIT, MeshLab GPL, CGAL GPL/commercial, libigl MPL-2).

### Inferences
- The proxies that are directly scriptable from a Godot render: (1) orthographic silhouette masks, compared pairwise with IoU/Hu moments and as a confusability matrix across a batch; (2) embedding spread (DINO/SigLIP/DreamSim mean pairwise distance and nearest-neighbour distance) to detect oatmeal; (3) embedding distance of each asset to a set of owner-approved stills as an "on-style" score (the CSD thresholds quoted above are hypotheses; calibrate on your own approved/rejected sets); (4) expressive-range histograms over generator-side parameters and measurable outputs (bounding-box ratios, part count, surface area/volume ratio, silhouette fill ratio, edge density). None of these were validated for hard-surface art in the sources.
- Proportion checks need no ML: the recipes already know their dimensions in metres, so a table of real-world ranges (rifle length, helmet width, door height, etc.) is a plain assertion. This is an engineering suggestion; the research gave no ready-made tool.
- Mesh checks (watertight, non-manifold, self-intersection, thin walls) are better done in C# at generation time on the recipe's own mesh than by an external library; they catch defects but, per 2606.18451, predict "quality" only weakly.
- Embedding similarity answers "same family as the approved set" and "too close to another sample", not "well made". Use it as a sameness detector and outlier filter, with the pairwise VLM/human for the rest.

### Gaps
- No validated silhouette readability metric, form-hierarchy metric or value-grouping metric in the literature found.
- Licences for most libraries are not verified (only trimesh MIT, DreamSim code MIT, DINOv3 custom licence seen).
- CLIP/DINO thresholds for "same style" are model- and domain-specific; no source for hard-surface props.
- Compton's original essay and Smith & Whitehead's own metric definitions were not read at primary source in full.

## Q4. Studios and tool vendors automating art QA / style conformance; VLMs for art review in production

### Takeaway
I found no published case of a studio using a VLM or script to lint a style guide on 3D assets. The nearest published work is VLM game-QA research, which targets bugs and visual regression, not art direction.

### Cited Findings
- VideoGameQA-Bench (2025): benchmark of VLMs on game QA including visual regression (comparing screenshots against stated acceptable/unacceptable variations; the authors argue pixel diffs are inadequate because some differences are intended) and UI unit tests. — [VideoGameQA-Bench](https://arxiv.org/html/2505.15952v1)
- An industrial gameplay-video QA study (2026) tests general VLMs plug-and-play with retrieval-augmented and judge-based enhancements for bug detection, not style compliance. — [arXiv 2603.22706](https://arxiv.org/html/2603.22706v1)
- Tutorial quality testing with VLMs answering questions about game frames (earlier example of the same pattern). — [arXiv 2408.08396](https://arxiv.org/html/2408.08396v1)

### Inferences
- The transferable idea is rule-plus-tolerance regression: a short list of acceptable/unacceptable variations in words, checked on renders, rather than pixel diff. Your "baselines the owner approves" design in the repo's recent commits is of that type.

### Gaps
- No GDC talk, studio blog or vendor documentation found on art-bible-as-checklist or style-guide linting, despite searching. GDC Vault, ArtStation, 80.lv and Polycount were not searched systematically. Absence of results is not evidence that no studio does it.

## Q5. How procedural-generation projects curated and filtered output

### Takeaway
What I could source shows curation by design of the parts and rules, not by a post-hoc quality filter: hand-made part kits, hand-made tile sets, authored systems that generate. Few details on rejection sampling or parameter-range curation were reachable.

### Cited Findings
- Borderlands: every manufacturer has its own parts set; lead designer Kevin Duke put parts at about 250 in Borderlands 2 and 1300-1600 in Borderlands 3; developers said the random system could generate 16-17 million weapon variations; Borderlands 4's "30 billion guns" is a press claim. Borderlands 4 adds licensed parts for cross-manufacturer mixing. No source reached how bad combinations are rejected. — [Fandom feature](https://www.fandom.com/articles/borderlands-3-how-trusting-an-algorithm-accidentally-built-gearbox-an-empire), [Notebookcheck](https://www.notebookcheck.net/Borderlands-4-to-feature-30-billion-unique-weapons-thanks-to-procedual-generation-and-weapon-customization.1085980.0.html), [Game Informer (video summary only)](https://www.gameinformer.com/exclusive/2025/06/27/how-gearbox-designs-billions-of-guns-in-borderlands-4)
- No Man's Sky: engine registers the skeleton of each creature and builds on it; Sean Murray described the risk of hand-authored palette rules giving "red planets with red skies and red terrain and red creatures"; a 2016 piece says the design deliberately yields "a lot of the mundane". Secondary reporting; GDC Vault listing of McKendrick's talk exists. — [GamesBeat](https://gamesbeat.com/unraveling-the-mysteries-of-no-mans-skys-18-quintillion-planets/), [PC Powerplay via PressReader](https://www.pressreader.com/australia/pcpowerplay/20160601/281479275649884), [GDC Vault](https://gdcvault.com/play/1024265/)
- Townscaper / Bad North (Oskar Stålberg): wave function collapse assembling from handcrafted tilesets; a reported limitation is directional artefacts. Game Developer has an interview about how Townscaper generates towns. — [Game Developer](https://www.gamedeveloper.com/game-platforms/how-townscaper-works-a-story-four-games-in-the-making), [80.lv](https://80.lv/articles/using-wave-function-collapse-algorithm-for-dioramas)
- Caves of Qud: the story-producing mechanisms are "not random" but carefully authored systems (Grinblat, Unity interview); GDC 2018/2019 talks on history and village generation exist, but I did not read them. — [Unity resource](https://unity.com/resources/systems-driven-design-in-caves-of-qud), [GDC Vault 1025379](https://gdcvault.com/play/1025379/Procedurally-Generating-History-in-Caves)
- Infinigen Indoors (CVPR 2024): constraint DSL plus a solver (greedy simulated annealing) rather than rejection sampling; the search did not surface a rejection step. — [Infinigen Indoors](https://arxiv.org/html/2406.11824)
- Spore: procedural texturing and animation for any player-built creature; the limits (complexity limits, part attributes) are mentioned in secondary sources only. — [IEEE Spectrum](https://spectrum.ieee.org/engineering-spore), [Hecker](https://chrishecker.com/How_To_Animate_a_Character_You%27ve_Never_Seen_Before)

### Inferences
- The common thread (sourced weakly) is that quality lives in authored building blocks and hard rules (manufacturer part sets, tilesets, authored systems), so generated outputs are within range by construction. This matches your recipes-plus-grammar architecture; a pre-screening script is then mainly a regression guard on the range and a sameness detector.

### Gaps
- Dwarf Fortress: not found.
- Borderlands rejection/validation of combinations, No Man's Sky creature constraints, Spore design constraints, Infinigen's per-asset validity checks: no primary source reached. GDC Vault slides and talk transcripts were not read.
