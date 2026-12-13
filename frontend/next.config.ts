import type { NextConfig } from 'next';
const nextConfig: NextConfig = {
  output: 'standalone',
  images: {
    remotePatterns: [
      { protocol: 'https', hostname: 'media.api-sports.io' },
      { protocol: 'https', hostname: 'crests.football-data.org' },
    ],
    // Allowed quality values. Next.js rejects any q= not in this list with 400.
    // 90 is used for all player portraits; 75 kept for backwards compatibility.
    qualities: [75, 90],
    // Srcset candidates tuned to actual player portrait render sizes.
    // Prevents Next.js from serving oversized images for small avatars
    // and ensures sharp 2× retina candidates for larger portraits.
    deviceSizes: [640, 750, 828, 1080, 1200],
    imageSizes: [48, 64, 96, 128, 200, 260, 320, 520],
    // Prefer WebP for browsers that support it
    formats: ['image/webp'],
  },
  turbopack: {
    rules: {
      '*.css': {
        loaders: ['@tailwindcss/turbopack'],
      },
    },
  },
};
export default nextConfig;
