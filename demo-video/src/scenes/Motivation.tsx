import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { clamp } from "../theme";

const MotivationInner = () => {
  const frame = useTime();
  return (
    <div style={{ position: "absolute", left: 200, top: 250, width: 1500 }}>
      <SectionLabel index="01" label="Motivation" />
      <Reveal
        text="A 2D floor plan is precise, but reading it as a space takes training."
        delay={6}
        stagger={2}
        style={{ marginTop: 34, fontFamily: "Instrument Serif", fontSize: 88, lineHeight: 1.05, color: "#101B2D" }}
      />
      <div
        style={{
          marginTop: 44,
          width: 1260,
          fontFamily: "Inter",
          fontSize: 36,
          lineHeight: 1.45,
          color: "#5D584F",
          opacity: interpolate(frame, [50, 70], [0, 1], clamp),
        }}
      >
        Lumen reconstructs a 3D model from a single photograph of a plan, and presents it at true scale in augmented reality, as a tabletop model or a walk-through.
      </div>
    </div>
  );
};

export const Motivation = Interactive.create({ Component: MotivationInner, layout: "absolute-fill" });
