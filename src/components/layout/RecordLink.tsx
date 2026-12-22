import { Link, useLocation, type LinkProps } from "react-router-dom";

export function RecordLink(props: LinkProps) {
  const { pathname, search, key } = useLocation();
  return <Link {...props} state={{ origin: pathname + search, sourceKey: key }} />;
}
