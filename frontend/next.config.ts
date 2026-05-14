import type { NextConfig } from "next";
const nextConfig: NextConfig = {
  output: 'export',
  images: { unoptimized: true }
  // 필요시: trailingSlash: true,
};
export default nextConfig;
