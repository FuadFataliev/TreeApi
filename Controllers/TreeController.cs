using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TreeApi.Data;
using TreeApi.DTO;
using TreeApi.Entities;
using TreeApi.Exceptions;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Controllers;

[ApiController]
[Authorize]
[Route("/api/v1/user/tree")]
public class TreeController : ControllerBase
{
    private readonly AppDbContext _db;
    public TreeController(AppDbContext db) { _db = db; }

    /// <summary>
    /// Returns the full tree structure which name is specified in <paramref name="treeName"/>
    /// </summary>
    /// <param name="treeName">Tree name</param>
    /// <returns>Full tree of <see cref="MNode"/></returns>
    /// <exception cref="BusinessException"></exception>
    [HttpGet]
    [Route("{treeName}")]
    public async Task<ActionResult<MNode>> GetTree(string treeName)
    {
        Validate(treeName, "Tree Name");

        var tree = await _db.Trees.Include(t => t.Nodes).FirstOrDefaultAsync(t => t.Name == treeName);
        
        if (tree != null)
        {
            var rootNode = await _db.Nodes.AsNoTracking().FirstOrDefaultAsync(n => n.TreeId == tree.Id && n.ParentId == null);
            if (rootNode == null)
                throw new BusinessException("Root node not found");

            var all = await _db.Nodes.AsNoTracking().Where(n => n.TreeId == tree.Id).ToListAsync();
            var mroot = BuildMNode(rootNode, all);

            return Ok(mroot);
        }    
        
        return NotFound($"There is no tree with {treeName} name");
    }

    /// <summary>
    /// Creates new tree with the <paramref name="treeName"/> name
    /// </summary>
    /// <param name="treeName"></param>
    /// <returns>Returns 200 and the root node of the tree</returns>
    /// <exception cref="BusinessException"></exception>
    [HttpPost]
    [Route("{treeName}")]
    public async Task<ActionResult<MNode>> AddTree(string treeName)
    {
        Validate(treeName, "Tree Name");

        if (await _db.Trees.AnyAsync(t => t.Name == treeName))
            throw new BusinessException($"A tree with the {treeName} name already exists");

        var tree = new Tree { Name = treeName };
        _db.Trees.Add(tree);
        await _db.SaveChangesAsync();
        
        var root = new Node { Name = treeName, TreeId = tree.Id, ParentId = null };
        _db.Nodes.Add(root);
        await _db.SaveChangesAsync();

        var rootNode = await _db.Nodes.AsNoTracking().FirstOrDefaultAsync(n => n.TreeId == tree.Id && n.ParentId == null);
        if (rootNode == null)
            throw new BusinessException("Root node not found");

        var all = await _db.Nodes.AsNoTracking().Where(n => n.TreeId == tree.Id).ToListAsync();
        var mroot = BuildMNode(rootNode, all);

        return Ok(mroot);
    }

    /// <summary>
    /// Adds new node with the data specified in <paramref name="newNode"/>
    /// </summary>
    /// <param name="newNode">Contains new node data</param>
    /// <returns>Returns <see cref="MNode"/> containing Id and Name</returns>
    /// <exception cref="BusinessException"></exception>
    [HttpPost]
    [Route("node")]
    public async Task<IActionResult> AddNode([FromBody] MNewNode newNode)
    {
        Validate(newNode.TreeName, "Tree Name");
        Validate(newNode.Name, "Node Name");
        Validate(newNode.ParentNodeId, "Parent Node Id");

        var tree = await _db.Trees.FirstOrDefaultAsync(t => t.Name == newNode.TreeName);
        if (tree == null) throw new BusinessException($"Tree '{newNode.TreeName}' does not exist");

        long? parentId = newNode.ParentNodeId;
        if (parentId == null)
        {
            var root = await _db.Nodes.FirstAsync(n => n.TreeId == tree.Id && n.ParentId == null);
            parentId = root.Id;
        }
        else
        {
            var parent = await _db.Nodes.FirstOrDefaultAsync(n => n.Id == parentId && n.TreeId == tree.Id);
            
            if (parent == null)
                throw new BusinessException("Parent node must belong to the same tree");
        }

        bool exists = await _db.Nodes.AnyAsync(n => n.TreeId == tree.Id && n.ParentId == parentId && n.Name == newNode.Name);
        
        if (exists)
            throw new BusinessException("A node with the same name already exists among siblings");

        var node = new Node { Name = newNode.Name, TreeId = tree.Id, ParentId = parentId };
        _db.Nodes.Add(node);
        await _db.SaveChangesAsync();

        var mnode = new MNode()
        {
            Id = node.Id,
            Name = node.Name
        };

        return Ok(mnode);
    }

    /// <summary>
    /// Deletes node with <paramref name="nodeId"/> Id
    /// </summary>
    /// <param name="nodeId">Node Id</param>
    /// <returns>Returns 200 on successful deletion</returns>
    /// <exception cref="BusinessException"></exception>
    [HttpDelete]
    [Route("node/{nodeId}")]
    public async Task<IActionResult> Delete(long nodeId)
    {
        Validate(nodeId, "Node Id");

        var node = await _db.Nodes.FirstOrDefaultAsync(n => n.Id == nodeId) ??
            throw new BusinessException($"No node with {nodeId} id");

        if (node.ParentId == null)
            throw new BusinessException("Cannot delete the root node");

        _db.Nodes.Remove(node);
        await _db.SaveChangesAsync();

        return Ok();
    }

    /// <summary>
    /// Changes the name of the node to <paramref name="mnode"/>.Name which Id is <paramref name="mnode"/>.Id
    /// </summary>
    /// <param name="mnode">Node data</param>
    /// <returns>Returns 200 on successful renaming</returns>
    /// <exception cref="BusinessException"></exception>
    [HttpPatch]
    [Route("node")]
    public async Task<IActionResult> Rename([FromBody] MNodeName mnode)
    {
        Validate(mnode.Id, "Node Id");
        Validate(mnode.Name, "Node Name");

        var node = await _db.Nodes.FirstOrDefaultAsync(n => n.Id == mnode.Id) ??
            throw new BusinessException("Node not found");

        if (node.ParentId == null)
            throw new BusinessException("Cannot rename the root node");

        bool isExist = await _db.Nodes.AnyAsync(n => 
            n.TreeId == node.TreeId &&
            n.ParentId == node.ParentId &&
            n.Id != node.Id &&
            n.Name == mnode.Name);

        if (isExist)
            throw new BusinessException("A node with the same name already exists among siblings");

        node.Name = mnode.Name;
        await _db.SaveChangesAsync();

        return Ok();
    }

    /// <summary>
    /// Recursively builds whole tree structure for the root <paramref name="node"/>
    /// </summary>
    /// <param name="node">Root node</param>
    /// <param name="all">All tree nodes</param>
    /// <returns>Returns whole tree structure</returns>
    private static MNode BuildMNode(Node node, List<Node> all)
    {
        var m = new MNode { Id = node.Id, Name = node.Name };
        var children = all.Where(n => n.ParentId == node.Id).OrderBy(n => n.Id);
        foreach (var ch in children)
        {
            m.Children.Add(BuildMNode(ch, all));
        }
        return m;
    }
}
