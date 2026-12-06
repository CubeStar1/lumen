import { linearTiming, TransitionSeries } from "@remotion/transitions";
import { slide } from "@remotion/transitions/slide";
import { AbsoluteFill, Easing, useVideoConfig } from "remotion";
import { Backdrop } from "./components/Backdrop";
import { Narration, voiceSeconds } from "./components/Narration";
import { Architecture } from "./scenes/Architecture";
import { Build } from "./scenes/Build";
import { Building } from "./scenes/Building";
import { Demo, recordingFrames } from "./scenes/Demo";
import { Motivation } from "./scenes/Motivation";
import { Outro } from "./scenes/Outro";
import { Pipeline } from "./scenes/Pipeline";
import { Read } from "./scenes/Read";
import { Results } from "./scenes/Results";
import { Title } from "./scenes/Title";

export type DemoVideoProps = {
  readonly recording: string;
};

const PLACEHOLDER_SECONDS = 30;

const demoFrames = (fps: number, recording: string) => (recording ? recordingFrames(fps) : Math.round(PLACEHOLDER_SECONDS * fps));

/** Minimum scene lengths in seconds, in order; a scene grows to fit its narration. The app demo's length comes from the recording. */
const SECONDS = { title: 5, motivation: 7, recognition: 7, geometry: 5.5, building: 7, architecture: 9, pipeline: 10, evaluation: 7, closing: 5 };
type SceneId = keyof typeof SECONDS;

/** Narration starts once the incoming transition has settled, and the scene holds a little after it ends. */
const VOICE_LEAD = 1.2;
const VOICE_TAIL = 1.3;

const sceneFrames = (id: SceneId, fps: number) => Math.round(Math.max(SECONDS[id], VOICE_LEAD + voiceSeconds(id) + VOICE_TAIL) * fps);
const TRANSITIONS = 9;
const transitionFrames = (fps: number) => Math.round(fps * 1.1);
const SLIDE_EASING = Easing.bezier(0.65, 0, 0.35, 1);

export const totalFrames = (fps: number, recording: string) =>
  (Object.keys(SECONDS) as SceneId[]).reduce((sum, id) => sum + sceneFrames(id, fps), 0) + demoFrames(fps, recording) - TRANSITIONS * transitionFrames(fps);

export const DemoVideo = ({ recording }: DemoVideoProps) => {
  const { fps } = useVideoConfig();
  const timing = () => linearTiming({ durationInFrames: transitionFrames(fps), easing: SLIDE_EASING });
  return (
    <AbsoluteFill>
      <Backdrop />
      <TransitionSeries>
        <TransitionSeries.Sequence name="Title" durationInFrames={sceneFrames("title", fps)}>
          <Title name="Title" style={{ justifyContent: "center", alignItems: "center" }} />
          <Narration id="title" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Motivation" durationInFrames={sceneFrames("motivation", fps)}>
          <Motivation name="Motivation" />
          <Narration id="motivation" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Plan recognition" durationInFrames={sceneFrames("recognition", fps)}>
          <Read name="Plan recognition" />
          <Narration id="recognition" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Geometry generation" durationInFrames={sceneFrames("geometry", fps)}>
          <Build name="Geometry generation" />
          <Narration id="geometry" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Application" durationInFrames={demoFrames(fps, recording)}>
          <Demo name="Application" recording={recording} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Multi-storey" durationInFrames={sceneFrames("building", fps)}>
          <Building name="Multi-storey" />
          <Narration id="building" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Architecture" durationInFrames={sceneFrames("architecture", fps)}>
          <Architecture name="Architecture" />
          <Narration id="architecture" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Pipeline" durationInFrames={sceneFrames("pipeline", fps)}>
          <Pipeline name="Pipeline" />
          <Narration id="pipeline" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Evaluation" durationInFrames={sceneFrames("evaluation", fps)}>
          <Results name="Evaluation" />
          <Narration id="evaluation" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
        <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing()} />
        <TransitionSeries.Sequence name="Closing" durationInFrames={sceneFrames("closing", fps)}>
          <Outro name="Closing" style={{ justifyContent: "center", alignItems: "center" }} />
          <Narration id="closing" at={VOICE_LEAD} />
        </TransitionSeries.Sequence>
      </TransitionSeries>
    </AbsoluteFill>
  );
};
