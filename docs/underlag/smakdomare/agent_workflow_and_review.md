# AI as first taste-judge: agent workflow, taste capture and review ergonomics

Scope: getting Claude / Claude Code (state as of December 2026) to attempt subjective visual judgements, structuring the workflow so the judgement is not self-flattering, capturing one owner's taste, presenting AI-screened work to one reviewer, and measuring whether the AI judge is worth listening to.

Verification note. Anthropic pages were read with WebFetch (a small model summarises the page). Where I give text in quotation marks it is what the fetch returned as an exact quote; I re-checked the long ones (prompting best practices, Claude Code best practices, Sonnet 5.5 guide) against the saved raw page text. Items from the harness-design and demystifying-evals posts and the arXiv abstracts come from fetch-tool excerpts only and should be re-read at source before being quoted in a final report. arXiv abstracts were returned as summaries (the tool refused to reproduce them verbatim), so those are paraphrase, not quotes. Anything marked UNVERIFIED comes from memory or from a search snippet only.

---

## 1. Prompting: getting Claude to commit to a visual judgement instead of declining

### Takeaway
Anthropic has no dedicated page on "subjective visual judgement" or on reducing hedging, and I found no Anthropic text that tells Claude to refuse taste judgements. The usable guidance is indirect but consistent. (a) Give Claude a way to see its output (screenshots, browser tools, crop/zoom). (b) Give it concrete, named criteria and few-shot calibration examples, so "taste" becomes "does this meet these stated principles". (c) Put the judge in a separate agent and tune it sceptical. (d) Tell it to commit to a choice. The decline "I cannot judge taste" is a prompt/framing problem to be solved with criteria plus forced output structure, not a model limitation documented by Anthropic.

### Cited Findings

**Evaluator-optimizer and ground truth**
- Evaluator-optimizer is defined as "one LLM call generates a response while another provides evaluation and feedback in a loop." It is "particularly effective when we have clear evaluation criteria" and when "iterative refinement provides measurable value". The post also says LLM responses "can be demonstrably improved when a human articulates their feedback". — [Building effective agents](https://www.anthropic.com/engineering/building-effective-agents)
- Agents need environmental feedback: "it's crucial for the agents to gain 'ground truth' from the environment at each step". Agents "can then pause for human feedback at checkpoints or when encountering blockers." — [Building effective agents](https://www.anthropic.com/engineering/building-effective-agents)

**Anthropic's own generator/evaluator design for subjective frontend quality (closest match to this use case)**
- "Separating the agent doing the work from the agent judging it proves to be a strong lever to address this issue." (the issue being self-grading leniency) — [Harness design for long-running apps](https://www.anthropic.com/engineering/harness-design-long-running-apps)
- "agents tend to respond by confidently praising the work—even when, to a human observer, the quality is obviously mediocre." and "agents reliably skew positive when grading their own work." — same post
- "tuning a standalone evaluator to be skeptical turns out to be far more tractable"; the separation "doesn't immediately eliminate that leniency on its own", so the evaluator still has to be tuned. — same post
- Design grading criteria quoted in the post: "Does the design feel like a coherent whole rather than a collection of parts?"; "Is there evidence of custom decisions, or is this template layouts, library defaults, and AI-generated patterns?"; and "'does this follow our principles for good design?' gives Claude something concrete to grade against." — same post
- The evaluator was given a browser: "I gave the evaluator the Playwright MCP, which let it interact with the live page directly". — same post
- Calibration: "I calibrated the evaluator using few-shot examples with detailed score breakdowns." and "This ensured the evaluator's judgment aligned with my preferences, and reduced score drift across iterations." — same post. This is the pattern for encoding one owner's taste.

**Give Claude a way to see and verify**
- "Provide verification tools: ... Tools that let Claude verify UI work are helpful, such as the computer use tool, the browser use tool, or a browser automation MCP server." — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices) (long-horizon section)
- Claude Code best practices list "A browser screenshot next to the mockup" as a check Claude can run, and say: "ask Claude for *evidence*: the command it ran and its output, or the screenshot. 'All tests pass' on its own tells you very little". — [Claude Code best practices](https://code.claude.com/docs/en/best-practices)
- Same page: "Once Claude says it's done, you can also run /verify in the session, which has Claude build and run the app and look at the result. That catches the kind of problem that tests and typechecks miss." — [Claude Code best practices](https://code.claude.com/docs/en/best-practices)
- Vision: "give Claude a crop tool or agent skill. Testing has shown consistent uplift on image evaluations when Claude is able to 'zoom' in on relevant regions of an image." Also "You can also use these models to analyze videos by breaking them up into frames." — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices)
- Sonnet 5.5 guide: for dense visual inputs "give Claude Sonnet 5.5 a way to crop, zoom, or run code on the image"; for charts, tools at `high` effort beat no tools at `max` effort. — [Prompting Claude Sonnet 5.5](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-sonnet-5-5)

**Frontend/aesthetics guidance (naming the failure mode so the model can critique against it)**
- "without guidance, models can default to generic patterns that create what users call the 'AI slop' aesthetic." The official snippet starts "You tend to converge toward generic, 'on distribution' outputs." and tells the model to avoid "Overused font families (Inter, Roboto, Arial, system fonts)", "Clichéd color schemes (particularly purple gradients on white backgrounds)", "Predictable layouts and component patterns", "Cookie-cutter design that lacks context-specific character". It also says "Dominant colors with sharp accents outperform timid, evenly-distributed palettes." — [Prompting best practices, Frontend design](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices)
- Cookbook (search snippet only, page not read in full): three strategies — guide specific design dimensions (typography, colour, motion, backgrounds), point to design inspirations without being over-prescriptive, and explicitly call out the defaults you don't want. — [Cookbook: coding prompting for frontend aesthetics](https://platform.claude.com/cookbook/coding-prompting-for-frontend-aesthetics); related [Improving frontend design through Skills](https://claude.com/blog/improving-frontend-design-through-skills). The related claim that heavy pixel-level specs made output worse is one practitioner's report (Medium), not Anthropic's.

**Committing / not hedging (indirect)**
- Official sample prompt: "When you're deciding how to approach a problem, choose an approach and commit to it. Avoid revisiting decisions unless you encounter new information that directly contradicts your reasoning. If you're weighing two approaches, pick one and see it through." — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices). This is about task approach, not opinions; applying it to taste verdicts is my inference.
- Anti-stalling prompt for Sonnet 5.5: "Keep working until everything the user asked for is done, and only stop to ask when you can't go on without the user or before a risky step." The guide says at low/medium effort the model "sometimes checks in before the work is done". — [Prompting Claude Sonnet 5.5](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-sonnet-5-5)
- Few-shot: "A few well-crafted examples ... improve accuracy and consistency"; "Include 3–5 examples for best results." Multishot examples also shape reasoning in thinking blocks. — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices)
- Structured/forced output: when asking for JSON on tasks that include "ranking items", the Sonnet 5.5 guide says to use structured outputs and add "Think the problem through before you answer." so the model thinks first; `high` effort with that line approaches `xhigh` accuracy. — [Prompting Claude Sonnet 5.5](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-sonnet-5-5). Useful for a forced-choice schema (winner, confidence, reason, failed criteria).

**Judge design from Anthropic's eval post (fetch-tool excerpts)**
- "LLM-as-judge graders should be closely calibrated with human experts"; listed weakness "Requires calibration with human graders for accuracy". — [Demystifying evals for AI agents](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)
- "give the LLM a way out, like providing an instruction to return 'Unknown' when it doesn't have enough information." — same post. Note the tension for this use case: an "Unknown" exit is what makes the model decline. Make it a structured low-confidence verdict plus a forced pick, not a bare exit (inference).
- "grade each dimension with an isolated LLM-as-judge rather than using one to grade all dimensions"; "You won't know if your graders are working well unless you read the transcripts and grades from many trials." — same post

### Inferences
- Declines are best removed by changing the question from "is this good?" to a closed, criteria-bound task: "Of A and B, which better matches look-sheet lines 1-6? Return winner, confidence 0-100, the single line it fails, and what you would change." Anthropic's own evaluator succeeds because criteria were written down and calibrated by few-shot examples, not because the model has taste.
- The "AI slop" naming is a ready-made critique axis: the judge can be told what generic output looks like (default look, template feel) and be asked whether a candidate shows custom decisions. For procedural 3D assets the equivalent is a list of the generator's known clichés, which the owner's rejects will reveal.
- The Sonnet 5.5 guide's own warning that prompts to "think less" don't work, and that low effort skips checks, suggests running the judge at `high` (not `low`). The Claude Code docs warn that a reviewer "asked to find problems will always find *something*", so a judge needs a cutoff criterion ("skip style", severity gate) to avoid noise.

### Gaps
- No Anthropic document found that says how to prevent a refusal to give a taste opinion, or that quantifies hedging in visual critique. I did not test Claude's behaviour directly.
- I did not find Anthropic text on asking for stated confidence and calibration of those confidences for visual tasks; calibration of verbalised confidence is not established here.
- The cookbook notebook and the "Improving frontend design through Skills" post were not read in full.

---

## 2. Separation of roles: fresh-context and different-model reviewers, blind to the author

### Takeaway
Self-grading skews positive, and a separate, sceptical, blind evaluator is the lever Anthropic itself uses; the LLM-judge literature adds specific biases (self-preference, position, verbosity) to control with swapped-order pairs and a different model family where possible.

### Cited Findings
- Anthropic: agents "reliably skew positive when grading their own work"; separating worker from judge is "a strong lever", but the evaluator must still be tuned to be sceptical. — [Harness design](https://www.anthropic.com/engineering/harness-design-long-running-apps)
- Claude Code docs: "A fresh reviewer does help, because it hasn't seen your reasoning, which is a different thing from delegating." Also "You get parallelism or a fresh pair of eyes out of it, but not a smarter answer." — [Claude Code best practices](https://code.claude.com/docs/en/best-practices)
- Same page: `/code-review` "reviews the diff in a fresh subagent that hasn't seen your conversation"; a second session "is also the easiest independent reviewer you can get ... without having watched it being written". A reviewer with `tools: Read, Grep, Glob` "can't edit anything, and that limit is enforced by Claude Code rather than requested in a prompt." — [Claude Code best practices](https://code.claude.com/docs/en/best-practices)
- Caveat on cost: "a fresh subagent first has to gather context your conversation already had, so it can end up *slower*". — same page
- Subagent docs: "Each subagent starts with a fresh, isolated context window. It doesn't see your conversation history, the skills you've already invoked, or the files Claude has already read. Claude composes a delegation message that summarizes the task, and the subagent works from there." The exception is a fork, which inherits the parent conversation. — [Subagents](https://code.claude.com/docs/en/sub-agents). So blindness is only as good as the delegation message: the brief must not contain the author's report or verdict (inference).
- Subagent model: set via `model` field ("sonnet, opus, haiku, or fable", or a full model ID); default is the parent's model. Per-invocation parameter overrides the definition. — [Subagents](https://code.claude.com/docs/en/sub-agents)
- Subagent docs show nested patterns such as "a reviewer subagent that dispatches a verifier per finding". — [Subagents](https://code.claude.com/docs/en/sub-agents)
- Self-preference bias (paraphrase of abstract): GPT-4 and Llama 2 can recognise their own text with non-trivial accuracy without fine-tuning; fine-tuning shows a linear correlation between self-recognition and self-preference, with controlled experiments suggesting a causal link. — [Panickssery, Bowman, Feng 2024, arXiv 2404.13076](https://arxiv.org/abs/2404.13076). Text only; I did not find it replicated for images.
- MT-Bench paper names "position, verbosity, and self-enhancement biases" and reports strong judges reach "over 80% agreement" with human preferences, comparable to human-human agreement (fetch excerpts). — [Zheng et al. 2023, arXiv 2306.05685](https://arxiv.org/abs/2306.05685). The paper's mitigations include swapping answer positions (from memory, UNVERIFIED in this session).
- MLLM-as-a-Judge (paraphrase): multimodal judges show "remarkable human-like discernment in Pair Comparison" but "significant divergence from human preferences in Scoring Evaluation and Batch Ranking"; they report "diverse biases, hallucinatory responses, and inconsistencies in judgment" and conclude MLLMs should not yet be treated as fully reliable evaluators (GPT-4V era). — [Chen et al. 2024, arXiv 2402.04788](https://arxiv.org/abs/2402.04788)
- Anthropic evals post: grade each dimension with its own isolated judge. — [Demystifying evals](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)

### Inferences
- Design: author agent produces candidates; judge agent receives only images plus the look sheet (not the author's report, code, or which candidate is newer); judged in pairs, both orders; disagreement across orders = "tie / low confidence". This is robust to position bias and matches the best-supported judge mode (pairwise) in MLLM-as-a-Judge.
- Prefer pairwise or best-of-small-N over absolute 1-10 scores for the AI judge, given the MLLM-as-a-Judge divergence on scoring and batch ranking. Ranking a long list can be built from many pairs (tournament) (inference).
- Using a different model family than the generator (if a second family is available) is the standard way to reduce self-preference; I did not find a source quantifying this for image judgement. Using a different Claude tier than the one that wrote the generator code is only a partial mitigation.
- Interesting existing example: this repo's own CLAUDE.md defines `verifier` (blind to diff, code and report) and `comparator` (pair A/B called twice in swapped order, "never scores"), matching the literature. That is the project's own configuration, not an external source.

### Gaps
- No source found that measures self-preference specifically for a model judging images that were produced by code the same model wrote. 
- Panickssery abstract was summarised, not read verbatim; MT-Bench position-swap mitigation not re-verified.
- I did not retrieve any 2025–2026 papers on multimodal judge bias after GPT-4V; the MLLM-as-a-Judge result is older than current models and may be out of date.

---

## 3. Capturing one person's taste: reference sets, look sheets, and preference elicitation

### Takeaway
What is documented: Anthropic recommends few-shot calibration of the evaluator on the owner's own scored examples. The HCI work on human-in-the-loop design optimisation shows that a small number of comparative choices over adaptive galleries can tune a design; exact comparison counts I could not verify.

### Cited Findings
- Anthropic's evaluator was calibrated "using few-shot examples with detailed score breakdowns", which "ensured the evaluator's judgment aligned with my preferences, and reduced score drift across iterations." — [Harness design](https://www.anthropic.com/engineering/harness-design-long-running-apps)
- Claude prompting guide: 3-5 well-crafted, diverse, structured examples in `<example>` tags; Claude can be asked to evaluate examples for relevance and diversity. — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices)
- Memory/state across sessions: the guide recommends state in files, e.g. "Be prescriptive about how it should start" a fresh context, since models discover state from the filesystem. — [Prompting best practices](https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices). So a `taste/` folder of approved/refused images with one-line reasons is the natural memory format (inference).
- EvalGen finding: "criteria drift" — users need criteria to grade outputs, but grading outputs helps them define the criteria; some criteria depend on the outputs seen, so criteria cannot be fully defined up front. Its method: the user grades a subset of outputs, and the grades select the evaluator implementations that best match. — [Shankar et al., Who Validates the Validators?, arXiv 2404.12272](https://arxiv.org/abs/2404.12272) (paraphrase of abstract)
- Sequential Gallery (Koyama, Sato, Goto; ACM TOG 39(4), SIGGRAPH 2020): a user-in-the-loop method called sequential plane search; uses Bayesian optimisation "to minimize the queries users must answer", presenting options in an adaptive grid gallery; found satisfactory solutions in fewer iterations than baselines on synthetic functions; a preliminary user study suggests novices can complete photo-enhancement tasks. — [arXiv 2005.04107](https://arxiv.org/abs/2005.04107). Query counts not obtained (the PDF was binary to the fetch tool). A copy is saved at `/home/fredrik/.claude/projects/-home-fredrik-spacemmo/164fd655-340c-507e-a888-1f10c078d461/tool-results/webfetch-1797421094863-880vtm.pdf` and can be read with `pdftotext` if wanted.
- Sequential Line Search (Koyama, Sato, Sakamoto, Igarashi; ACM TOG 36(4), Art. 48, 2017): decomposes an n-dimensional optimisation into a sequence of one-dimensional line-search queries answerable by human processors; applied to photo colour enhancement (6 parameters) and material BRDF design. — [Search result summary of the paper listing](https://api.crossref.org/works/10.1145%2F3072959.3073598), preprint at [koyama.xyz](https://koyama.xyz/project/sequential_line_search/download/preprint.pdf) (not read).
- Picbreeder: users pick the images they like from a set of 15 candidates to produce the next generation; the selection acts as fitness; users can branch from others' published images. Images are CPPN-encoded. — [Search summary of Secretan et al. 2011 and related sources](https://arxiv.org/pdf/1407.5719) (not read in full; primary paper "Picbreeder: A Case Study in Collaborative Evolutionary Exploration of Design Space", Evolutionary Computation 2011).
- Dueling bandits survey: preference-based online learning from pairwise comparisons when numeric rewards are unavailable; covers regret and PAC sample-complexity settings. — [Bengs, Busa-Fekete, El Mesaoudi-Paul, Hüllermeier, JMLR 22 (2021)](https://jmlr.org/papers/v22/18-546.html). It gives no number of comparisons for taste elicitation in this use case.
- Best-worst scaling is reported more reliable than rating scales at equal annotation count; full pairwise comparison needs on the order of N² annotations (see section 4 for sources).

### Inferences
- Concrete taste memory (not sourced as one practice; assembled from the above): a folder of accepted and refused images each with the owner's one-line reason; a look sheet whose lines are written as answerable yes/no or A-vs-B questions (as in the "coherent whole" / "custom decisions" criteria Anthropic uses); the judge receives 3-5 accepted and 3-5 refused as few-shot exemplars, rotated.
- Criteria drift implies the look sheet is a living document: refusals the sheet can't explain should create a new line, and old lines get re-checked against recent decisions. Don't expect a one-time written taste spec to survive.
- Sequential-search literature suggests asking the owner for few, informative comparisons chosen by the system (adaptive), not random browsing, and operating on a small number of continuous parameters (e.g. generator knobs) rather than per-image taste (inference; evidence is for photo/BRDF parameters, not 3D asset generators).

### Gaps
- No verified figure for how many human choices these methods need (Sequential Line Search, Sequential Gallery, Picbreeder, dueling bandits). Needs the papers' user-study sections. Typical values recalled from memory (tens of queries) are UNVERIFIED and should not be quoted.
- Design Galleries (Marks et al. 1997) and interactive evolutionary computation surveys (Takagi 2001) were not retrieved.
- No source found on written "art bible as answerable questions", or on growing reference sets from accept/reject, from a 2024–2026 practitioner pipeline. Not found, not claimed.

---

## 4. Reviewer ergonomics: presenting AI-screened candidates so one human decides fast and consistently

### Takeaway
Pairwise/comparative judgement is generally more consistent than rating scales for subjective items, though speed gains are small; automation bias is real and is reduced by making the reviewer commit independently, showing the AI's reasoning and confidence, and by accountability. Evidence on specific audit rates and fatigue for creative review was not found.

### Cited Findings
- Pairwise vs rating, a gesture-evaluation study: higher inter-rater reliability for pairwise, about 25 s per pairwise judgement versus 31 s for a rating-scale judgement; small sample, presented tentatively. — [To Rate or Not To Rate, arXiv 2108.05709](https://arxiv.org/pdf/2108.05709) (from a search summary, not read)
- Best-Worst Scaling is "significantly more reliable" than rating scales at equal annotation count; pairwise avoids rating-scale granularity problems but needs a large number of annotations. — [Kiritchenko & Mohammad, arXiv 1712.01765](https://arxiv.org/pdf/1712.01765) (search summary)
- Machine-translation evaluation (2025): side-by-side comparative setting got higher inter-annotator agreement than MQM error annotation. — [arXiv 2502.17797](https://arxiv.org/html/2502.17797v1) (search summary)
- Legal tasks (2026 benchmark, per summary): comparative judgements recovered the intended quality ordering better than rubric scores in under half the annotation time, for both humans and LLM autograders. — source URL not captured (arXiv 2605.25240 appeared in the same search and is the likely source; UNVERIFIED)
- Automation bias: "the tendency to over-rely on automation"; commission errors (following wrong advice) and omission errors. Pooled analysis of four healthcare studies: erroneous advice was followed more often with decision support than without, risk ratio 1.26 (95% CI 1.11-1.44). Mitigators listed: training and emphasising user accountability; presenting advice position on screen, attaching updated confidence levels, and "providing information rather than recommendations". Evidence for mitigation is limited and training evidence mixed; accountability helped only when users felt accountable. — [Goddard, Roudsari, Wyatt, JAMIA 2012](https://pmc.ncbi.nlm.nih.gov/articles/PMC3240751)
- 2025 review (search snippet): increased verification effort "has been shown to reduce complacency toward AI mis-recommendations". — [Romeo & Conti 2025, AI & Society](https://link.springer.com/article/10.1007/s00146-025-02422-7)
- Same search: a 2025 survey of XAI user studies found automation bias in most but not all, possibly where participants had no incentive to review properly, and weaker where domain experts did tasks like their real work — [arXiv 2507.10208](https://arxiv.org/pdf/2507.10208) (search summary; not read).
- Claude Code docs: "ask Claude for *evidence*... reading the output is faster than rerunning the check yourself." — [Best practices](https://code.claude.com/docs/en/best-practices)
- Anthropic evals post: once a system is robust, "it's sufficient to use human review only occasionally"; and you must read transcripts and grades from many trials to know graders work. — [Demystifying evals](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)

### Inferences
- Interface: for each decision slot, show 2 (or 4 at most) candidates side by side with identical camera, lighting and scale; a ranked shortlist of a few items, each with the AI's one-line reason and a stated confidence; a separate "rejected pile" contact sheet, each tile with the AI's reject reason, for spot checks. The owner records accept/reject/"other" plus a one-line reason which flows into the reference set. All drawn from the sources above on pairwise reliability and from automation-bias mitigation (confidence attached, information rather than bare recommendation); the specific layout is my synthesis, not tested.
- Anti-rubber-stamp: sometimes present the pair without the AI's pick first (owner decides blind to the AI), then reveal; and seed known-bad and known-good items into the stream (inference from automation bias and the "verification effort" finding). Not validated for creative review.
- Audit rate for the rejected pile: no source gives one; a rule such as "owner always sees a random k of the AI's rejects per batch and the AI's lowest-confidence rejects", and tracking how many are overturned, makes the rate adaptive (inference).

### Gaps
- No evidence found specific to content-moderation triage, medical-imaging triage queues, or creative tools on reject-pile audit rates or review fatigue. The automation-bias evidence is from clinical decision support and aviation, not visual art direction.
- No numeric study of pick-best-of-N grid size vs decision time for taste decisions was found.
- Review fatigue as such not sourced.

---

## 5. Measuring whether the AI judge is worth listening to

### Takeaway
Hold the owner's past decisions as a labelled test set; measure agreement per criterion and per pair type, including agreement under swapped order; and re-measure after changing the judge prompt, model or look sheet. Anthropic's own advice and EvalGen both say judge quality must be established against human labels and re-checked as criteria drift.

### Cited Findings
- "LLM-as-judge graders should be closely calibrated with human experts"; "Requires calibration with human graders for accuracy". — [Demystifying evals](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)
- "You won't know if your graders are working well unless you read the transcripts and grades from many trials." — same post
- Anthropic's calibrated evaluator "reduced score drift across iterations." — [Harness design](https://www.anthropic.com/engineering/harness-design-long-running-apps)
- EvalGen: the user grades a subset of outputs; those grades pick the evaluator implementation that best aligns; qualitative study found alignment "subjective and iterative", with criteria drift. — [arXiv 2404.12272](https://arxiv.org/abs/2404.12272) (paraphrase)
- Benchmark of agreement: strong LLM judges reach over 80% agreement with human preference, said to match human-human agreement — [MT-Bench paper](https://arxiv.org/abs/2306.05685). This is for text chat assistants and crowd/expert pooled preferences, not for one owner's taste in 3D assets.
- MLLM judges diverge from humans in scoring and batch ranking but track humans in pair comparison — [arXiv 2402.04788](https://arxiv.org/abs/2402.04788) (paraphrase)

### Inferences
- A usable bank: the owner's last ~50-100 decisions, each as a pair (or accept/refuse) with the one-line reason; split part as few-shot exemplars for the judge, part held out as the test set, never shown to it. Report raw agreement and the swapped-order consistency; also agreement on confident verdicts only, and the share of owner-overturned rejects. The exact thresholds for "stop trusting" are a decision, not something I found a source for. A defensible rule from this material: compare against the human-human ceiling (the owner's own agreement with themselves on re-shown pairs, test-retest) rather than against 100%.
- Re-run the held-out bank whenever the judge's model, effort, prompt or look sheet changes (model updates change behaviour; see Anthropic's note that effort levels are recalibrated between models).
- Because of criteria drift, treat sustained decline in agreement on recent decisions as a signal to update the look sheet, not just to distrust the judge.

### Gaps
- No published report found of a team doing exactly this for an LLM judge of subjective visual quality. EvalGen is the closest and is about text outputs.
- No source for how large a held-out set is needed, or for a stop-trusting threshold.
- "Criteria drift" evidence is a small qualitative study (as summarised); generalisation not established.
