import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { Sequence3D } from "../components/Sequence3D";
import { clamp } from "../theme";

const BuildInner = () => {
  const frame = useTime();
  return (
    <>
      <Sequence3D folder="rise" files={200} delay={10} style={{ left: 600, top: 70, width: 1280, height: 960, opacity: interpolate(frame, [0, 12], [0, 1], clamp) }} />
      <div style={{ position: "absolute", left: 140, top: 250, width: 600 }}>
        <SectionLabel index="03" label="Geometry generation" />
        <Reveal
          text="Procedural 3D reconstruction."
          delay={6}
          stagger={3}
          style={{ marginTop: 24, fontFamily: "Instrument Serif", fontSize: 92, color: "#101B2D", lineHeight: 1.0 }}
        />
        <div
          style={{
            marginTop: 32,
            fontFamily: "Inter",
            fontSize: 31,
            lineHeight: 1.45,
            color: "#5D584F",
            opacity: interpolate(frame, [34, 52], [0, 1], clamp),
          }}
        >
          Walls are extruded from the cleaned wall graph, doors and windows are cut at their measured offsets, and floors are triangulated and textured by room type.
        </div>
      </div>
    </>
  );
};

export const Build = Interactive.create({ Component: BuildInner, layout: "absolute-fill" });
