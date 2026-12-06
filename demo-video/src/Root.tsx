import "./fonts";
import { Composition, type CalculateMetadataFunction } from "remotion";
import { DemoVideo, totalFrames, type DemoVideoProps } from "./DemoVideo";

const calculateMetadata: CalculateMetadataFunction<DemoVideoProps> = ({ props }) => ({
  durationInFrames: totalFrames(60, props.recording),
});

export const RemotionRoot = () => {
  return (
    <Composition
      id="DemoVideo"
      component={DemoVideo}
      fps={60}
      width={1920}
      height={1080}
      calculateMetadata={calculateMetadata}
      defaultProps={{ recording: "recording/lumen-app-demo.mp4" }}
    />
  );
};
