export interface AboutFeature {
  id: string;
  title: string;
  desc: string;
  iconName: 'gift' | 'calendar' | 'heart' | 'account-group';
}

export interface AboutPageData {
  badge: string;
  title: string;
  subtitle: string;
  features: AboutFeature[];
  visionTitle: string;
  visionDesc: string;
}
