/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2021/5/17 
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System.Collections;
using System.Collections.Generic;

namespace FH.AssetBundleBuilder.Ed
{
    //最终要给mapnode 对应一个asset_bundle
    internal partial class BundleNode : IEnumerable<AssetObj>
    {
        private static int S_NODE_ID_GEN = 0;

        public readonly int Id;

        private readonly string _Name = null;
        private string _NameWithGuid = null;
        private string _TempName = null;
        private bool _SortDirty = true;

        internal bool _IsSceneNode = false;

        internal List<AssetObj> _main_objs = new List<AssetObj>();
        internal List<AssetObj> _dep_objs = new List<AssetObj>();

        internal HashSet<BundleNode> _dep_nodes = new HashSet<BundleNode>();
        internal HashSet<BundleNode> _reverse_dep_nodes = new HashSet<BundleNode>();

        internal HashSet<BundleNode> _virtual_dep_nodes = new HashSet<BundleNode>();
        internal HashSet<BundleNode> _virtual_reverse_dep_nodes = new HashSet<BundleNode>();
        private HashSet<string> _tags;


        public BundleNode(string name)
        {
            Id = S_NODE_ID_GEN++;
            _Name = name;
        }


        public List<AssetObj> GetMainObjs()
        {
            return _main_objs;
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public bool IsSceneNode()
        {
            return _IsSceneNode;
        }


        public List<AssetObj> GetDepObjs()
        {
            return _dep_objs;
        }


        public HashSet<BundleNode> GetDepNodes()
        {
            return _dep_nodes;
        }

        public void AddDepNode(BundleNode dep)
        {
            if (dep == this)
                return;
            _dep_nodes.Add(dep);
            dep._reverse_dep_nodes.Add(this);
        }

        public void AddVirtualDepNode(BundleNode dep)
        {
            if (dep == this)
                return;
            _virtual_dep_nodes.Add(dep);
            dep._virtual_reverse_dep_nodes.Add(this);
        }

        public void GetAllVirtualDepNodes(HashSet<BundleNode> out_nodes)
        {
            foreach (var p in _virtual_dep_nodes)
            {
                if (out_nodes.Contains(p))
                    continue;
                out_nodes.Add(p);
                p.GetAllVirtualDepNodes(out_nodes);
            }
        }

        public void GetAllDepNodes(HashSet<BundleNode> out_nodes)
        {
            foreach (var p in _dep_nodes)
            {
                if (out_nodes.Contains(p))
                    continue;
                out_nodes.Add(p);
                p.GetAllDepNodes(out_nodes);
            }
        }

        public override string ToString()
        {
            if (null == _Name)
                return base.ToString();
            return _Name;
        }

        private static List<string> _temp_guid_list = new List<string>();

        public string GetFinalNodeName()
        {
            _SortAssets();

            if (null != _Name)
                return _Name;

            if (null != _NameWithGuid)
                return _NameWithGuid;

            {
                _temp_guid_list.Clear();
                if (_main_objs.Count > 0)
                {
                    foreach (var p in _main_objs)
                    {
                        foreach (var p2 in p.GetFiles())
                        {
                            _temp_guid_list.Add(p2.GUID);
                        }
                    }
                }
                else if (_dep_objs.Count > 0)
                {
                    foreach (var p in _dep_objs)
                    {
                        foreach (var p2 in p.GetFiles())
                        {
                            _temp_guid_list.Add(p2.GUID);
                        }
                    }
                    _temp_guid_list.Sort();
                    _NameWithGuid = _temp_guid_list[0];
                }

                _temp_guid_list.Sort();
                _NameWithGuid = "u_" + _temp_guid_list[0].ToLower();
                return _NameWithGuid;
            }
        }

        private void _SortAssets()
        {
            if (!_SortDirty)
                return;

            _main_objs.Sort(AssetObj.Comparer);
            _dep_objs.Sort(AssetObj.Comparer);
            _SortDirty = false;
        }
        

        public string GetNodeName()
        {
            if (null != _Name)
                return _Name;

            if (_TempName != null)
                return _TempName;
            _TempName = $"u_{Id}";
            return _TempName;
        }


        public HashSet<string> Tags
        {
            get
            {
                if (_tags == null)
                    _tags = new HashSet<string>();
                return _tags;
            }
        }

        public void AddTags(HashSet<string> other)
        {
            if (_tags == null)
                _tags = new HashSet<string>();

            foreach (var p in other)
            {
                _tags.Add(p);
            }
        }

        public string[] GenTagsArray()
        {
            if (_tags == null || _tags.Count == 0)
                return System.Array.Empty<string>();

            List<string> ret = new List<string>(_tags.Count);
            foreach (var p in _tags)
            {
                ret.Add(p);
            }
            ret.Sort();
            return ret.ToArray();
        }



        public IEnumerator<AssetObj> GetEnumerator()
        {
            foreach (var a in _main_objs)
                yield return a;
            foreach (var a in _dep_objs)
                yield return a;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }



        public void MoveToMain(AssetObj obj, AssetObj.EAssignState state)
        {
            if (_NameWithGuid != null)
            {
                BuilderLog.Error("名字已经创建了，不能添加新节点了");
                return;
            }

            if (obj.BundleNode != null && obj.BundleNode != this)
            {
                obj.BundleNode._main_objs.Remove(obj);
                obj.BundleNode._dep_objs.Remove(obj);
            }
            obj.BundleNode = this;
            obj.AssignState = state;
            _main_objs.Add(obj);
            _SortDirty = true;
        }

        public void MoveToDep(AssetObj obj, AssetObj.EAssignState state)
        {
            if (obj.BundleNode != null && obj.BundleNode != this)
            {
                obj.BundleNode._main_objs.Remove(obj);
                obj.BundleNode._dep_objs.Remove(obj);
            }
            obj.BundleNode = this;
            obj.AssignState = state;
            _dep_objs.Add(obj);
            _SortDirty = true;
        }
    }
}
