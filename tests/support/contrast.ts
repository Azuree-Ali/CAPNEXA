import { expect, type Locator } from "@playwright/test";

export async function expectReadable(locator: Locator) {
  const ratio = await locator.evaluate((node) => {
    const luminance = (color: string) => {
      const rgb =
        color
          .match(/\d+(?:\.\d+)?/g)
          ?.slice(0, 3)
          .map(Number) ?? [];
      const linear = rgb.map((channel) => {
        const value = channel / 255;
        return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
    };
    let element: Element | null = node;
    let bg = getComputedStyle(element).backgroundColor;
    while (element.parentElement && /rgba\(.*, 0\)/.test(bg)) {
      element = element.parentElement;
      bg = getComputedStyle(element).backgroundColor;
    }
    const background = luminance(bg);
    const text = luminance(getComputedStyle(node).color);
    return (Math.max(background, text) + 0.05) / (Math.min(background, text) + 0.05);
  });
  expect(ratio).toBeGreaterThanOrEqual(4.5);
}
