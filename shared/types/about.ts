export type AboutFeatureIconName =
  | 'gift'
  | 'calendar'
  | 'heart'
  | 'account-group'
  | 'link'
  | 'shield-lock'
  | 'contacts'
  | 'palette';

export interface AboutFeature {
  id: string;
  title: string;
  desc: string;
  iconName: AboutFeatureIconName;
}

export interface AboutStep {
  id: string;
  number: string;
  title: string;
  desc: string;
}

export interface AboutPageData {
  badge: string;
  title: string;
  highlight: string;
  subtitle: string;
  steps: AboutStep[];
  features: AboutFeature[];
  visionTitle: string;
  visionDesc: string;
}
