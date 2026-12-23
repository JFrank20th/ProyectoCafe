import { ImageResponse } from 'next/og';

export const alt = 'Grieta Café — Café de origen, revista de una micro-tostaduría';
export const size = { width: 1200, height: 630 };
export const contentType = 'image/png';

export default function OpenGraphImage() {
  return new ImageResponse(
    (
      <div
        style={{
          width: '100%',
          height: '100%',
          display: 'flex',
          position: 'relative',
          background: '#533C2F',
          color: '#FBF8F1',
          fontFamily: 'Georgia, "Times New Roman", serif',
          overflow: 'hidden',
        }}
      >
        <div
          style={{
            position: 'absolute',
            right: -140,
            top: -160,
            width: 620,
            height: 620,
            borderRadius: 9999,
            background: '#D98B36',
            opacity: 0.9,
          }}
        />
        <div
          style={{
            position: 'absolute',
            right: 90,
            top: 60,
            width: 360,
            height: 360,
            borderRadius: 9999,
            border: '2px solid rgba(233,230,220,0.35)',
          }}
        />
        <div
          style={{
            position: 'absolute',
            left: 0,
            right: 0,
            bottom: 0,
            height: 160,
            background: '#2E3111',
          }}
        />
        <div
          style={{
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'space-between',
            padding: '64px 72px',
            width: '100%',
            height: '100%',
            position: 'relative',
          }}
        >
          <div style={{ display: 'flex', flexDirection: 'column' }}>
            <div
              style={{
                fontSize: 22,
                letterSpacing: 8,
                textTransform: 'uppercase',
                color: '#D1C4A1',
                fontFamily: 'Arial, Helvetica, sans-serif',
                fontWeight: 700,
              }}
            >
              Café · Encuentro · Origen
            </div>
            <div
              style={{
                marginTop: 28,
                fontSize: 88,
                lineHeight: 1.02,
                fontWeight: 700,
                maxWidth: 820,
              }}
            >
              Grieta Café
            </div>
            <div
              style={{
                marginTop: 18,
                fontSize: 34,
                lineHeight: 1.25,
                color: '#E9E6DC',
                fontStyle: 'italic',
                maxWidth: 720,
              }}
            >
              El café nace en la grieta de la montaña
            </div>
          </div>
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              fontFamily: 'Arial, Helvetica, sans-serif',
              fontSize: 22,
              color: '#D1C4A1',
            }}
          >
            <span>Revista de una micro-tostaduría de autor</span>
            <span style={{ color: '#D98B36', fontWeight: 700, letterSpacing: 3 }}>
              GRIETA CAFÉ
            </span>
          </div>
        </div>
      </div>
    ),
    size,
  );
}
