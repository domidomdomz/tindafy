import { ImageResponse } from "next/og";

export const alt = "Tindafy — Philippine retail POS & inventory";
export const size = { width: 1200, height: 630 };
export const contentType = "image/png";

export default function OpenGraphImage() {
  return new ImageResponse(
    (
      <div
        style={{
          width: "100%",
          height: "100%",
          display: "flex",
          flexDirection: "column",
          justifyContent: "space-between",
          background: "linear-gradient(145deg, #101815 0%, #1b6b43 55%, #f2f5f1 55%)",
          padding: 72,
          fontFamily: "Georgia, serif",
        }}
      >
        <div style={{ display: "flex", flexDirection: "column", gap: 16, color: "#f3f7f4" }}>
          <div style={{ fontSize: 28, letterSpacing: 4, textTransform: "uppercase", opacity: 0.85 }}>
            Philippine retail POS
          </div>
          <div style={{ fontSize: 84, fontWeight: 700, lineHeight: 1.05 }}>Tindafy</div>
        </div>
        <div style={{ display: "flex", flexDirection: "column", gap: 8, color: "#17211b", maxWidth: 560 }}>
          <div style={{ fontSize: 36, fontWeight: 600 }}>Multi-branch inventory · offline checkout</div>
          <div style={{ fontSize: 28, opacity: 0.85 }}>Operational receipts in PHP · Tindafy API</div>
        </div>
      </div>
    ),
    { ...size },
  );
}
