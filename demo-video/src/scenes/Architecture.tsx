import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Logo } from "../components/Logo";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import type { LogoName } from "../data/logos";
import { accent, clamp, easeOut } from "../theme";

type Item = { readonly logo: LogoName; readonly name: string; readonly detail: string };
type Tier = { readonly title: string; readonly where: string; readonly items: readonly Item[]; readonly notes?: readonly string[] };

const TIERS: readonly Tier[] = [
  {
    title: "Client",
    where: "iPad · on device",
    items: [
      { logo: "unity", name: "Unity 6 (URP)", detail: "Rendering, UI and procedural meshes" },
      { logo: "csharp", name: "C#", detail: "App logic, mesh and stair generation" },
      { logo: "apple", name: "ARKit · AR Foundation", detail: "Plane detection, anchors, lighting" },
    ],
  },
  {
    title: "Server",
    where: "Laptop on the same network",
    items: [
      { logo: "fastapi", name: "FastAPI", detail: "REST API and background jobs" },
      { logo: "python", name: "Python 3.12", detail: "Geometry reconstruction pipeline" },
      { logo: "pydantic", name: "Pydantic", detail: "Typed plan schema and validation" },
      { logo: "numpy", name: "NumPy · Shapely", detail: "Polygons, wall graph, room faces" },
    ],
  },
  {
    title: "Model",
    where: "Cloud API",
    items: [
      { logo: "openai", name: "OpenAI vision model", detail: "Structured JSON extraction from the image" },
    ],
    notes: [
      "Returns walls, openings, room labels, stairs and printed dimensions in pixel coordinates",
      "The server converts them to metres and validates the result",
      "Raw answers are stored with each plan, so the geometry can be rebuilt without new calls",
    ],
  },
];
const LINKS = ["HTTP · JSON", "Image + schema"];
const CARD_W = 470;
const GAP = 160;
const LEFT = (1920 - 3 * CARD_W - 2 * GAP) / 2;
const TOP = 330;

const TierCard = ({ tier, index }: { readonly tier: Tier; readonly index: number }) => {
  const frame = useTime();
  const delay = 20 + index * 16;
  return (
    <div
      style={{
        position: "absolute",
        left: LEFT + index * (CARD_W + GAP),
        top: TOP,
        width: CARD_W,
        height: 610,
        padding: "34px 34px",
        borderRadius: 24,
        backgroundColor: "#FDFCF9",
        boxShadow: "0 1px 0 rgba(16,27,45,0.06), 0 40px 80px -40px rgba(16,27,45,0.3)",
        opacity: interpolate(frame, [delay, delay + 12], [0, 1], clamp),
        translate: `0 ${interpolate(frame, [delay, delay + 26], [40, 0], { ...clamp, easing: easeOut })}px`,
      }}
    >
      <div style={{ fontFamily: "Inter", fontSize: 34, fontWeight: 600, color: "#101B2D" }}>{tier.title}</div>
      <div style={{ marginTop: 4, fontFamily: "Inter", fontSize: 22, color: "#8C867A" }}>{tier.where}</div>
      <div style={{ marginTop: 30, display: "flex", flexDirection: "column", gap: 26 }}>
        {tier.items.map((item, i) => (
          <div
            key={item.name}
            style={{
              display: "flex",
              alignItems: "center",
              gap: 22,
              opacity: interpolate(frame, [delay + 14 + i * 6, delay + 26 + i * 6], [0, 1], clamp),
            }}
          >
            <div
              style={{
                width: 68,
                height: 68,
                flexShrink: 0,
                borderRadius: 16,
                backgroundColor: "#F3F0E8",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <Logo name={item.logo} size={38} />
            </div>
            <div>
              <div style={{ fontFamily: "Inter", fontSize: 26, fontWeight: 600, color: "#101B2D" }}>{item.name}</div>
              <div style={{ marginTop: 3, fontFamily: "Inter", fontSize: 21, lineHeight: 1.35, color: "#6F6A60" }}>{item.detail}</div>
            </div>
          </div>
        ))}
      </div>
      {tier.notes ? (
        <div style={{ marginTop: 30, display: "flex", flexDirection: "column", gap: 14 }}>
          {tier.notes.map((note, i) => (
            <div
              key={note}
              style={{
                display: "flex",
                gap: 12,
                fontFamily: "Inter",
                fontSize: 21,
                lineHeight: 1.4,
                color: "#5D584F",
                opacity: interpolate(frame, [delay + 30 + i * 8, delay + 42 + i * 8], [0, 1], clamp),
              }}
            >
              <span style={{ color: accent }}>•</span>
              <span>{note}</span>
            </div>
          ))}
        </div>
      ) : null}
    </div>
  );
};

const Link = ({ label, index }: { readonly label: string; readonly index: number }) => {
  const frame = useTime();
  const p = interpolate(frame, [60 + index * 14, 84 + index * 14], [0, 1], { ...clamp, easing: easeOut });
  const left = LEFT + (index + 1) * CARD_W + index * GAP;
  return (
    <div style={{ position: "absolute", left, top: TOP + 120, width: GAP, opacity: p }}>
      <div
        style={{
          position: "absolute",
          left: 0,
          right: 0,
          top: -58,
          textAlign: "center",
          fontFamily: "JetBrains Mono",
          fontSize: 18,
          lineHeight: 1.3,
          color: accent,
        }}
      >
        {label}
      </div>
      <div style={{ marginLeft: 10, height: 3, width: (GAP - 20) * p, backgroundColor: accent, borderRadius: 2 }} />
      <div style={{ position: "absolute", right: 4, top: -9, fontFamily: "Inter", fontSize: 18, color: accent }}>▶</div>
      <div style={{ position: "absolute", left: 4, top: -9, fontFamily: "Inter", fontSize: 18, color: accent }}>◀</div>
    </div>
  );
};

const ArchitectureInner = () => (
  <>
    <div style={{ position: "absolute", left: LEFT, top: 96, width: 1600 }}>
      <SectionLabel index="06" label="System architecture" />
      <Reveal
        text="Three tiers: the device, a local server and the model."
        delay={6}
        stagger={2}
        style={{ marginTop: 20, fontFamily: "Instrument Serif", fontSize: 76, color: "#101B2D", lineHeight: 1.05 }}
      />
    </div>
    {TIERS.map((tier, i) => (
      <TierCard key={tier.title} tier={tier} index={i} />
    ))}
    {LINKS.map((label, i) => (
      <Link key={label} label={label} index={i} />
    ))}
  </>
);

export const Architecture = Interactive.create({ Component: ArchitectureInner, layout: "absolute-fill" });
