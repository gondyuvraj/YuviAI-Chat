export function BrandLogo({ size = 28 }) {
  return (
    <img
      src="/yuviai-logo.png"
      alt="YuviAI logo"
      width={size}
      height={size}
      style={{
        width: size,
        height: size,
        display: 'block',
        flexShrink: 0,
        objectFit: 'contain',
        borderRadius: Math.round(size * 0.22),
      }}
    />
  );
}
