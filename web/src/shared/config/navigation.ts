import {
  ChartBarIcon,
  Cog6ToothIcon,
  CurrencyDollarIcon,
  QueueListIcon,
  Squares2X2Icon,
} from "@heroicons/react/24/outline";
import { type ComponentType, type SVGProps } from "react";

export type NavItem = {
  label: string;
  href: string;
  icon: ComponentType<SVGProps<SVGSVGElement>>;
};

export const NAV_ITEMS: NavItem[] = [
  {
    label: "Журнал расходов",
    href: "/expenses",
    icon: QueueListIcon,
  },
  {
    label: "Каталог продуктов",
    href: "/products",
    icon: Squares2X2Icon,
  },
  {
    label: "История цен",
    href: "/price-history",
    icon: CurrencyDollarIcon,
  },
  {
    label: "Аналитика",
    href: "/analytics",
    icon: ChartBarIcon,
  },
  {
    label: "Настройки",
    href: "/settings",
    icon: Cog6ToothIcon,
  },
];
