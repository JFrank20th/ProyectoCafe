import type { Config } from 'tailwindcss'

const config: Config = {
  content: ['./src/**/*.{js,ts,jsx,tsx,mdx}'],
  theme: {
    extend: {
      colors: {
        background: 'hsl(var(--background))',
        foreground: 'hsl(var(--foreground))',
        border: 'hsl(var(--border))',
        input: 'hsl(var(--input))',
        ring: 'hsl(var(--ring))',
        primary: {
          DEFAULT: 'hsl(var(--primary))',
          foreground: 'hsl(var(--primary-foreground))',
        },
        secondary: {
          DEFAULT: 'hsl(var(--secondary))',
          foreground: 'hsl(var(--secondary-foreground))',
        },
        muted: {
          DEFAULT: 'hsl(var(--muted))',
          foreground: 'hsl(var(--muted-foreground))',
        },
        accent: {
          DEFAULT: 'hsl(var(--accent))',
          foreground: 'hsl(var(--accent-foreground))',
        },
        card: {
          DEFAULT: 'hsl(var(--card))',
          foreground: 'hsl(var(--card-foreground))',
        },
        /* Tokens de marca GRIETA (espejo de src/brand/tokens.ts). */
        ocre: 'var(--brand-ocre)',
        arena: 'var(--brand-arena)',
        oliva: 'var(--brand-oliva)',
        cafe: 'var(--brand-cafe)',
        hueso: 'var(--brand-hueso)',
        ambar: 'var(--brand-ambar)',
        tinta: 'var(--brand-ink)',
        crema: 'var(--brand-crema)',
        paper: 'var(--brand-paper)',
      },
      fontFamily: {
        display: ['var(--font-brand-display)', 'Georgia', 'Times New Roman', 'serif'],
        body: ['var(--font-brand-body)', 'Helvetica Neue', 'Arial', 'sans-serif'],
        label: ['var(--font-brand-label)', 'Montserrat', 'Arial', 'sans-serif'],
      },
      borderRadius: {
        lg: 'var(--radius)',
        md: 'calc(var(--radius) - 2px)',
        sm: 'calc(var(--radius) - 4px)',
      },
    },
  },
  plugins: [],
}

export default config
